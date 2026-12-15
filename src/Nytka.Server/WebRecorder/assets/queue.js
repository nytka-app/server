// The offline queue: every chunk is stored before it is sent and removed only once the server answered for it,
// so a dropped connection, a closed tab or a crash loses nothing that was already encoded.

import { MEDIA_TYPE } from './chunk.js';

/** In memory; what the tests and a browser without IndexedDB use. */
export function memoryStore() {
  const items = new Map();
  let next = 1;
  return {
    async add(item) {
      const id = next++;
      items.set(id, { ...item, id });
      return id;
    },
    async list() {
      return [...items.values()];
    },
    async remove(id) {
      items.delete(id);
    },
    async count() {
      return items.size;
    },
  };
}

/** IndexedDB, so the queue survives a reload. */
export function idbStore(name = 'nytka-recorder') {
  const opened = new Promise((resolve, reject) => {
    const request = indexedDB.open(name, 1);
    request.onupgradeneeded = () => request.result.createObjectStore('queue', { keyPath: 'id', autoIncrement: true });
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
  const run = async (mode, action) => {
    const db = await opened;
    return new Promise((resolve, reject) => {
      const transaction = db.transaction('queue', mode);
      const request = action(transaction.objectStore('queue'));
      transaction.oncomplete = () => resolve(request.result);
      transaction.onerror = () => reject(transaction.error);
      transaction.onabort = () => reject(transaction.error);
    });
  };
  return {
    add: (item) => run('readwrite', (store) => store.add(item)),
    list: () => run('readonly', (store) => store.getAll()),
    remove: (id) => run('readwrite', (store) => store.delete(id)),
    count: () => run('readonly', (store) => store.count()),
  };
}

/**
 * Sends one queued item. The answer says what to do with it:
 *  sent     the server holds it (202, or 200 for a repeat): remove it
 *  rejected the server will never take it (400, 409, 413, 415): remove it and count it
 *  auth     the token is wrong or lacks the scope (401, 403): keep everything and ask for a token
 *  retry    the server or the network failed: keep it and try again later
 */
export async function sendOne(item, { token, fetchImpl = fetch, base = '' }) {
  const url = item.kind === 'wav'
    ? `${base}/api/v1/import/audio?startedAt=${encodeURIComponent(item.startedAt)}`
    : `${base}/api/v1/chunks`;
  const type = item.kind === 'wav' ? 'audio/wav' : MEDIA_TYPE;
  let response;
  try {
    response = await fetchImpl(url, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': type },
      body: item.body,
    });
  } catch {
    return 'retry';
  }
  if (response.status === 200 || response.status === 202) {
    return 'sent';
  }
  if (response.status === 401 || response.status === 403) {
    return 'auth';
  }
  if (response.status >= 400 && response.status < 500 && response.status !== 408 && response.status !== 429) {
    return 'rejected';
  }
  return 'retry';
}

/** Sends the queue in order until it is empty or something stops it. Returns { sent, rejected, state }. */
export async function drain(store, deps) {
  let sent = 0;
  let rejected = 0;
  for (const item of await store.list()) {
    const outcome = await sendOne(item, deps);
    if (outcome === 'sent' || outcome === 'rejected') {
      await store.remove(item.id);
      if (outcome === 'sent') {
        sent += 1;
      } else {
        rejected += 1;
      }
      continue;
    }
    return { sent, rejected, state: outcome };
  }
  return { sent, rejected, state: 'empty' };
}

/** Milliseconds to wait before the next try: half as long as it has been failing, at least a second. */
export function retryDelayMs(failingForMs, random = Math.random) {
  return Math.max(1000, (failingForMs / 2) * (0.75 + random() * 0.5));
}
