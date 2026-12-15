# Nytka, more than one kind of recorder: the server side

The app learns to speak to recorders other than the Omi pendant (nytka-app/android
[`docs/specs/multi-device.md`](https://github.com/nytka-app/android/blob/main/docs/specs/multi-device.md):
models, drivers, stored audio). This spec says what the server must do so that a recorder with another
codec can never lose audio, and what it would take to decode one. The device survey behind both specs:
[`docs/research/2026-10-20-wearables.md`](../research/2026-10-20-wearables.md).

Verified against `main` at `b6d9fd1` on 2026-10-20.

Status: step 1 built (NYTKA-120): codec registry, `codecs` in `/api/v1/info`. Step 2 built (the Friend pendant's LC3, codec 40): see "When a second codec is accepted" for what was chosen. Tested with a synthetic tone, not with a pendant.

## Done when

1. `/api/v1/info` lists the chunk codecs this server decodes, as `codecs: [21]`.
2. A chunk with a codec the server does not list is refused with `400`, as today, with the codec in the
   message.
3. Every chunk stored before this change reads back unchanged: codec 21 and format version 1 keep their
   meaning and layout.
4. Adding a codec later is one registry entry plus a decoder, with no change to the wire layout.

## What exists today

- The chunk header already carries a codec byte at offset 5 (`docs/specs/v0.1.md`, "Wire format"), and
  `Chunk` keeps it (`src/Nytka.Audio/Frames/Chunk.cs:4`). `ChunkFormat.Read` refuses anything but
  `OpusFs320 = 21` (`src/Nytka.Audio/Frames/ChunkFormat.cs:47-50`) and stamps 21 on what it returns
  (`:108`).
- The body is stored as received and parsed again when a session is processed
  (`src/Nytka.Server/Pipeline/ProcessSessionHandler.cs:78`), for playback (`Api/AudioEndpoints.cs:74`), for
  card clips, speech classification and voice enrollment. No table has a codec column, so there is nothing
  to migrate.
- 20 ms frames at 16 kHz are fixed in `Frame.DurationMs` (`Frames/Frame.cs:6`),
  `Timeline.SampleRate`/`SamplesPerFrame` (`Decoding/Timeline.cs:13-14`), `OpusFrameDecoder` (always 320
  samples, else silence, `Decoding/OpusFrameDecoder.cs:17-31`) and `PlaybackMap`. Playback copies Opus
  packets into Ogg without decoding (`Api/AudioEndpoints.cs:42`, `People/CardClip.cs:22`).
- The app deletes a live chunk the server refuses with `400` (app CLAUDE.md, invariant 9). So a refused
  codec is lost audio unless the app knows before it captures.

## Design

### The codec registry

`ChunkFormat` gets a registry of codec values. Values are Nytka's own; 21 equals Omi's BLE value for the
same codec by history, and no other value is borrowed from Omi.

| Value | Codec | Frame | Rate | Accepted |
|---|---|---|---|---|
| 21 | Opus, one packet per frame | 20 ms | 16 kHz output | Yes (since v0.1) |
| 40 | LC3 | 10 ms | 16 kHz | Yes, when `liblc3` loads (the Docker image carries it) |
| 50 | AAC in ADTS | per frame header | UNKNOWN | Reserved: Bee, only if its audio stops being encrypted |

A reserved value is refused like any unknown value until its row says "Yes". The format version stays 1:
the layout does not change, only the set of accepted values. A version 2 is needed only if a codec needs
per-frame data the record header lacks.

Limitless, Plaud NotePin and Fieldy send Opus at 16 kHz and need no new value, provided the app delivers
20 ms packets. The app joins 10 ms Opus frames in pairs (RFC 6716 §3.2) rather than adding a value, so
`OpusFrameDecoder`, `Timeline` and playback stay as they are for every recorder planned in stage 2.

### `/api/v1/info`

`InfoResponse` gains `Codecs` (`IReadOnlyList<int>`), built from the registry's accepted rows. A server
without the field is read by the app as `[21]`; the app decodes JSON with `ignoreUnknownKeys`, so older
apps are unaffected. Before it captures from a recorder, the app checks the recorder's codec against this
list and refuses the connection with a fixed sentence when it is missing.

### The second codec: LC3 (built)

How each point of the plan came out:

- The registry is `Codecs` (`Frames/Codecs.cs`): value, name, frame length, decoder and an availability test. A row
  is accepted when it has a decoder and that decoder's library loads, so a server without `liblc3` lists
  `codecs: [21]` and refuses 40, with no setting to forget. `Frame.DurationMs` is the codec's frame length.
- `Timeline.Decode` picks the decoder from the frames' codec and lays them on a grid of that codec's frame length
  (10 ms for LC3, 160 samples), by capture time as before. A timeline holds one codec; the voice, VAD and batching
  code reads `timeline.FrameMs` and `timeline.SamplesPerFrame` instead of constants.
- Playback and card clips stay Ogg Opus. LC3 is decoded and encoded again with `OpusFrameEncoder`
  (`OpusTranscoder`): each run of frames that follow each other in capture time becomes whole 20 ms Opus frames
  (the last padded with silence) stamped with capture times, so gaps survive. WAV was the other choice: about 8
  times larger than Opus at 32 kbit/s, and every client would learn a second type. The cost is one more lossy
  step on LC3 audio, and a transcode per playback request or clip.
- A session holds one codec. `capture_sessions.codec` (migration 0072, default 21: every older session is Opus)
  is set by the first chunk; `ChunkStore` refuses another codec with `400` "A capture session uses one codec."
  A processed chunk loses its body, so the header byte could not answer this later.
- The decoder is `liblc3` (Google, Apache-2.0), built from a pinned, commit-checked tag by
  `scripts/fetch-liblc3.sh` into `src/Nytka.Audio/Native/` and called through P/Invoke (`Lc3FrameDecoder`). It is a
  shared library of about 423 KB (one C source set, no dependency beyond libm), and decoding 60 s of audio took
  about 25 ms in the test run (see the PR for the measurement). A damaged frame decodes to silence.

Known limits: a conversation whose frames mix two codecs is refused by `Timeline.Decode` (the session rule keeps
the app from producing one); the coverage report's phone-counter paths assume 20 ms frames; `liblc3` runs at 16 kHz
mono, 10 ms, which is what the Friend pendant sends.

## Roadmap

"More pendants" names Plaud and Bee. Bee firmware 0.6.1 and later encrypts audio, and Omi's connector says
it cannot read it (`bt_device.dart:626-640` in `BasedHardware/omi` at `afad3b7`), so ROADMAP.md now names
Plaud and Fieldy, both Opus, both on sale. Bee comes back only if that changes.

## Steps

1. Codec registry and `codecs` in `/api/v1/info`; refusal message names the codec; tests that a stored
   v1 chunk still reads. No hardware.
2. (Built, without hardware) per-codec frame length, LC3 decoder, playback for non-Opus, one codec
   per session.
