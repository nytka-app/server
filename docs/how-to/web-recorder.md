# Record from a browser

The server serves a small recorder page at `/record/`. It records the browser's microphone, keeps only the parts that
sound like speech, encodes them as Opus and posts them to the server's own `POST /api/v1/chunks`, the route the
Android app uses. A browser on iPhone, a laptop or a Chromebook is then a recorder with no app and no pendant.
Nothing new runs: the page is part of the server image and the same conversations, transcripts and search apply.

## What it does

| Step | Where | What happens |
|---|---|---|
| Capture | Browser | `getUserMedia` through an AudioWorklet, resampled to 16 kHz mono and cut into 20 ms frames |
| Voice detection | Browser | An adaptive energy gate: a frame counts as speech when it is a set multiple above the running noise floor; the 200 ms before speech and 800 ms after it are kept. These values are starting values, not measured ones |
| Encode | Browser | WebCodecs `AudioEncoder`, Opus at 24 kbps. A browser without it (an older Safari) sends 16 kHz WAV files to `POST /api/v1/import/audio` instead |
| Wire format | Browser | `application/vnd.nytka.frames.v1`, the same 38-byte header and frame records the app sends, at most 500 frames per chunk (the server accepts 1500 and 512 KiB) |
| Queue | Browser | Every chunk is written to IndexedDB before it is sent and removed only after the server answers `202` or `200`; a drop of the network or the server keeps it, and a retry backs off with jitter |
| Server | Server | The usual path: the chunk becomes a session, the server drops silence again, transcribes and forms conversations by capture time |

Times are the browser's clock when each frame was captured, so a chunk that waits in the queue still lands where it
was spoken.

## Use it

1. Open `https://<your server>/record/` in the browser. The microphone is available to a page only over HTTPS (or on
   `localhost`); on plain HTTP the page says so and does not start. Put the server behind a reverse proxy that
   terminates TLS, as in [Install the server](install.md).
2. Sign in with a token. Make a named token for the browser with `POST /api/v1/tokens` (see
   [tokens and scopes](../reference/configuration.md)), so you can revoke it alone. The token is kept in the browser's local storage and sent only to
   this server.
3. Press Record. The page asks for the microphone once. It keeps the screen awake where the browser allows it, because
   a browser stops a page that is not on screen; a recording that must survive a locked phone needs the app or a
   pendant.
4. Install it: use the browser's "Install" or "Add to Home Screen". It opens full screen and its queue still works
   offline.

## Security

- The page and its script are served without a token, so a browser can load them before sign-in; the API still needs
  one. The page ships a Content-Security-Policy that allows only its own files and connections to this server, no
  inline script, no framing, and a Permissions-Policy that gives the microphone to this origin only.
- The token needs the `admin` scope, because `POST /api/v1/chunks` does. It is a full-access token held in the
  browser: use a device you trust, and revoke it from the token list when the device is gone. A scope that can only
  record is a planned change (it needs a database migration, so it is its own PR).
- No audio is stored in the browser beyond the queue, and the queue empties as the server accepts chunks.

## Limits

- Not verified on real devices or in every browser. The unit tests run the encoder and the queue in Node and the
  page's headers on a test host; a chunk written by the same encoder is shown to become a conversation in the server's
  tests.
- A browser suspends a background page, so recording stops when the tab is hidden for long on a phone.
- Echo cancellation, noise suppression and gain are the browser's defaults for voice; they change what the gate hears.

## Develop it

The page is plain JavaScript modules under `src/Nytka.Server/WebRecorder/assets/`, embedded into the server
assembly (no build step, no package manager). Tests:

```bash
node --test --test-concurrency=1 tests/web-recorder/*.test.mjs   # encoder, resampler, gate, queue
dotnet test tests/Nytka.Server.Tests --filter "FullyQualifiedName~WebRecorder"
```

`tests/fixtures/web-recorder/chunk.bin` is a chunk written by the JavaScript encoder from `frames.json`; the .NET test
posts it and expects one conversation. Regenerate it with `UPDATE_FIXTURES=1 node --test ...` after changing the format.
