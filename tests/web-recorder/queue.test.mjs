import assert from 'node:assert/strict';
import { test } from 'node:test';
import { drain, memoryStore, retryDelayMs, sendOne } from '../../src/Nytka.Server/WebRecorder/assets/queue.js';

const reply = (...statuses) => {
  const calls = [];
  const fetchImpl = async (url, init) => {
    calls.push({ url, init });
    const status = statuses.shift();
    if (status === 'down') {
      throw new TypeError('network');
    }
    return { status };
  };
  return { fetchImpl, calls };
};

async function filled(count) {
  const store = memoryStore();
  for (let i = 0; i < count; i++) {
    await store.add({ kind: 'chunk', body: new Uint8Array([i]) });
  }
  return store;
}

test('a chunk goes to /chunks with the bearer token and its media type', async () => {
  const { fetchImpl, calls } = reply(202);
  assert.equal(await sendOne({ kind: 'chunk', body: new Uint8Array(1) }, { token: 'nyt_x', fetchImpl }), 'sent');
  assert.equal(calls[0].url, '/api/v1/chunks');
  assert.equal(calls[0].init.headers.Authorization, 'Bearer nyt_x');
  assert.equal(calls[0].init.headers['Content-Type'], 'application/vnd.nytka.frames.v1');
});

test('a WAV goes to the import route with its start time', async () => {
  const { fetchImpl, calls } = reply(202);
  await sendOne({ kind: 'wav', body: new Uint8Array(1), startedAt: '2026-12-15T10:00:00.000Z' }, { token: 't', fetchImpl });
  assert.equal(calls[0].url, '/api/v1/import/audio?startedAt=2026-12-15T10%3A00%3A00.000Z');
  assert.equal(calls[0].init.headers['Content-Type'], 'audio/wav');
});

test('200 and 202 remove the item; 400, 409 and 413 drop it as rejected', async () => {
  const store = await filled(5);
  const { fetchImpl } = reply(202, 200, 409, 413, 400);
  assert.deepEqual(await drain(store, { token: 't', fetchImpl }), { sent: 2, rejected: 3, state: 'empty' });
  assert.equal(await store.count(), 0);
});

test('a dropped connection or a 5xx keeps the item and everything behind it', async () => {
  for (const status of ['down', 503, 429, 408]) {
    const store = await filled(3);
    const { fetchImpl } = reply(202, status);
    assert.deepEqual(await drain(store, { token: 't', fetchImpl }), { sent: 1, rejected: 0, state: 'retry' });
    assert.equal(await store.count(), 2);
  }
});

test('401 and 403 stop the queue and keep the audio', async () => {
  for (const status of [401, 403]) {
    const store = await filled(2);
    const { fetchImpl } = reply(status);
    assert.equal((await drain(store, { token: 't', fetchImpl })).state, 'auth');
    assert.equal(await store.count(), 2);
  }
});

test('the retry delay grows with how long the link has been failing', () => {
  assert.equal(retryDelayMs(0, () => 0.5), 1000);
  assert.equal(retryDelayMs(60_000, () => 0.5), 30_000);
  assert.ok(retryDelayMs(3_600_000, () => 0.5) > retryDelayMs(60_000, () => 0.5));
});
