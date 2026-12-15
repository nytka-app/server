import { Recorder, opusEncoderAvailable } from './recorder.js';
import { drain, idbStore, memoryStore, retryDelayMs } from './queue.js';

const TOKEN_KEY = 'nytka.token';
const $ = (id) => document.getElementById(id);

const store = typeof indexedDB === 'undefined' ? memoryStore() : idbStore();
let token = localStorage.getItem(TOKEN_KEY);
let recorder = null;
let sent = 0;
let rejected = 0;
let draining = false;
let failingSince = null;
let timer = null;

function show(view) {
  $('signin').hidden = view !== 'signin';
  $('record').hidden = view !== 'record';
}

function say(id, text) {
  $(id).textContent = text;
}

async function refreshCounts() {
  say('queued', String(await store.count()));
  say('sent', String(sent));
  say('rejected', String(rejected));
}

async function pump() {
  if (draining || !token) {
    return;
  }
  draining = true;
  clearTimeout(timer);
  try {
    const result = await drain(store, { token });
    sent += result.sent;
    rejected += result.rejected;
    if (result.state === 'auth') {
      say('signin-error', 'The server refused this token. Sign in again; queued audio is kept.');
      show('signin');
    } else if (result.state === 'retry') {
      failingSince ??= Date.now();
      say('link', 'Waiting for the server. Audio is queued on this device.');
      timer = setTimeout(pump, retryDelayMs(Date.now() - failingSince));
    } else {
      failingSince = null;
      say('link', 'Connected.');
    }
  } finally {
    draining = false;
    await refreshCounts();
  }
}

async function signIn(candidate) {
  let response;
  try {
    response = await fetch('/api/v1/info', { headers: { Authorization: `Bearer ${candidate}` } });
  } catch {
    throw new Error('Cannot reach the server.');
  }
  if (response.status === 401 || response.status === 403) {
    throw new Error('The server does not accept this token.');
  }
  if (!response.ok) {
    throw new Error(`The server answered ${response.status}.`);
  }
  const info = await response.json();
  if (info.scope !== 'admin') {
    throw new Error('This token cannot upload audio. Create a named token with scope admin.');
  }
  token = candidate;
  localStorage.setItem(TOKEN_KEY, token);
}

async function toggle() {
  const button = $('toggle');
  if (recorder) {
    button.disabled = true;
    await recorder.stop();
    recorder = null;
    button.textContent = 'Start recording';
    button.dataset.state = 'idle';
    button.disabled = false;
    $('meter').value = 0;
    await pump();
    return;
  }
  const next = new Recorder({
    store,
    onLevel: (level) => { $('meter').value = Math.min(1, level * 8); },
    onQueued: () => { refreshCounts(); pump(); },
    onError: (error) => say('error', `Recording problem: ${error.message ?? error}`),
  });
  try {
    say('error', '');
    await next.start();
  } catch (error) {
    say('error', error.name === 'NotAllowedError' ? 'The browser blocked the microphone. Allow it for this site and try again.' : `Cannot start: ${error.message}`);
    return;
  }
  recorder = next;
  say('mode', next.mode === 'opus' ? 'Opus chunks' : 'WAV files (this browser has no Opus encoder)');
  button.textContent = 'Stop recording';
  button.dataset.state = 'recording';
}

async function main() {
  if (!window.isSecureContext) {
    say('insecure', 'The microphone needs HTTPS. Open this page through the https:// address of your server.');
    $('insecure').hidden = false;
    $('signin').hidden = true;
    return;
  }
  if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('sw.js', { scope: './' }).catch(() => {});
  }
  $('signin-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    say('signin-error', '');
    try {
      await signIn($('token').value.trim());
      $('token').value = '';
      show('record');
      pump();
    } catch (error) {
      say('signin-error', error.message);
    }
  });
  $('toggle').addEventListener('click', toggle);
  $('signout').addEventListener('click', () => {
    token = null;
    localStorage.removeItem(TOKEN_KEY);
    show('signin');
  });
  window.addEventListener('online', pump);
  document.addEventListener('visibilitychange', () => { if (!document.hidden) { pump(); } });
  say('encoder', (await opusEncoderAvailable()) ? 'Opus' : 'WAV');
  await refreshCounts();
  show(token ? 'record' : 'signin');
  pump();
}

main();
