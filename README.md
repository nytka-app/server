<!-- readme:header:start -->
<p>
  <a href="https://github.com/nytka-app/server/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/nytka-app/server/actions/workflows/ci.yml/badge.svg"></a>
  <img alt="last commit" src="https://img.shields.io/github/last-commit/nytka-app/server?label=last%20change">
</p>
<!-- readme:header:end -->

# Nytka server

Self-hosted server for the [Omi](https://github.com/BasedHardware/omi) AI pendant: drops silence from the audio it
receives, sends the speech to a transcription endpoint you choose, and turns the result into searchable
conversations, summaries, tasks and memories, served over an HTTP API, webhooks and MCP.

Docs: <https://hrabovskyi.online/projects/nytka/docs/>

<!-- readme:status:start -->
**Active, pre-1.0** (latest release [v0.37.0](https://github.com/nytka-app/server/releases), 2026-12-15). What works,
what is partial and what is not built yet is tracked on the [status page](docs/guide/status.md).
<!-- readme:status:end -->

```mermaid
flowchart LR
  pendant[Omi pendant] -- Bluetooth --> app[Nytka Android app]
  app -- "audio chunks over HTTPS" --> server[Nytka server]
  server -- "speech only, silence dropped" --> stt[Transcription endpoint you choose]
  server -- "closed conversations" --> llm[Language model you choose]
  server <--> db[(Postgres)]
  server -- "conversations, search, Ask" --> app
  server -- webhooks --> tools[Your other tools]
  server -- MCP --> agents[AI agents]
```

## Why

Omi's official app sends every recording to Omi's cloud for transcription and summarizing. Running Omi's own backend
instead takes a Google Cloud project with Firebase, Redis, Pinecone and an OpenAI key, with no Compose file
([its setup guide](https://github.com/BasedHardware/omi/blob/main/backend/README.md), read 2026-12-15). Nytka replaces
that cloud: its server keeps recordings, transcripts and models on a machine you run, and sets no quota. It is for
someone who already wears an Omi pendant and wants transcripts, search, summaries, tasks and memories without sending
their recordings to Omi's cloud. This repository is the server;
[nytka-app/android](https://github.com/nytka-app/android) is the companion app that replaces Omi's. Why it is built this
way: [vision](docs/vision.md).

How it compares, read from each project's own page on 2026-12-15. Every cell ends with a link to the page it was read
from; the link text is the date. A fact a project's page does not state is left out, not guessed (the same table is in
[the app's docs](https://github.com/nytka-app/android/blob/main/docs/explanation/comparison.md)).

| | Nytka | [Omi](https://github.com/BasedHardware/omi) (official app and backend) | [Chronicle](https://github.com/SimpleOpenSoftware/chronicle) | [LocusTether](https://github.com/thecloudcowboy/locus-tether) | [Riffado](https://github.com/riffado/riffado) (was OpenPlaud) |
|---|---|---|---|---|---|
| License | Apache-2.0 [2026-12-15](https://github.com/nytka-app/server/blob/main/LICENSE) | MIT [2026-12-15](https://github.com/BasedHardware/omi#license) | MIT [2026-12-15](https://github.com/SimpleOpenSoftware/chronicle#readme) | MIT [2026-12-15](https://github.com/thecloudcowboy/locus-tether#readme) | AGPL-3.0 [2026-12-15](https://github.com/riffado/riffado#readme) |
| Recorders | Omi pendant (supported); Limitless Pendant (pairable, not verified on real hardware); phone microphone, off by default [2026-12-15](https://github.com/nytka-app/android/blob/main/docs/devices.md) | Omi devices, with connectors for other wearables in the app source [2026-12-15](https://github.com/BasedHardware/omi/tree/main/app/lib/services/devices/connectors) | "OMI / Neo 1 Bluetooth wearables and phone mic capture" [2026-12-15](https://github.com/SimpleOpenSoftware/chronicle#whats-included) | Omi wearable [2026-12-15](https://github.com/thecloudcowboy/locus-tether#readme) | Plaud Note family [2026-12-15](https://github.com/riffado/riffado#readme) |
| Phone app | Android only [2026-12-15](https://github.com/nytka-app/android#recorders) | Flutter, iOS and Android [2026-12-15](https://github.com/BasedHardware/omi#readme) | Native iOS client; no Android client listed [2026-12-15](https://github.com/SimpleOpenSoftware/chronicle#whats-included) | Android only, "no iOS build has been attempted" [2026-12-15](https://github.com/thecloudcowboy/locus-tether#readme) | Web app, no phone app [2026-12-15](https://github.com/riffado/riffado#readme) |
| Self-host effort | Install script and Docker Compose [2026-12-15](#quick-start) | Your own Google Cloud project with Firebase, Redis, Pinecone and an OpenAI key; no Compose file [2026-12-15](https://github.com/BasedHardware/omi/blob/main/backend/README.md) | Install script, Docker or Kubernetes [2026-12-15](https://github.com/SimpleOpenSoftware/chronicle#readme) | An NVIDIA GPU host with CUDA, Docker, Ollama and Syncthing [2026-12-15](https://github.com/thecloudcowboy/locus-tether#readme) | Install script, Docker Compose, plus a Plaud account [2026-12-15](https://github.com/riffado/riffado#quick-start) |
| Choose your models | Any OpenAI-compatible transcription and language-model endpoint [2026-12-15](#what-it-does) | Backend is set up with an OpenAI key; a request for other providers is open [2026-12-15](https://github.com/BasedHardware/omi/issues/6878) | Deepgram and OpenAI, or local Parakeet and Ollama [2026-12-15](https://github.com/SimpleOpenSoftware/chronicle#readme) | faster-whisper and Ollama [2026-12-15](https://github.com/thecloudcowboy/locus-tether#readme) | Any OpenAI-compatible provider, or Whisper in the browser [2026-12-15](https://github.com/riffado/riffado#features) |
| Cost and quotas | Your own server and provider bills; Nytka sets no quota [2026-12-15](#why) | Free plan with transcripts, recaps and to-dos "ready later"; Pro, $269 a year, for live transcripts and the best cloud AI [2026-12-15](https://www.omi.me/pages/pricing) | Your own provider bills; the README states no quota [2026-12-15](https://github.com/SimpleOpenSoftware/chronicle#readme) | Your own hardware; the README states no quota [2026-12-15](https://github.com/thecloudcowboy/locus-tether#readme) | Your own provider bills; the README states no quota [2026-12-15](https://github.com/riffado/riffado#readme) |

Omi's free plan was quoted in October as 300 minutes and 30 questions a month; its pricing page no longer says that, so
this README does not repeat it. Rows for offline sync of the recorder's own storage, tags, raw-audio export and
TV-and-media filtering were removed because the other projects' pages do not state them; Nytka's side of those is in the
[feature guide](docs/explanation/features.md).

## What it does

- **Transcripts without the silence.** The server drops silence with Silero VAD (a small voice-activity model), sends
  only speech to any OpenAI-compatible transcription endpoint, and groups the result into conversations.
- **Titles, summaries, tasks and memories.** With a language model you choose, each closed conversation gets a title,
  a summary and tasks, and lasting facts about you become memories. The summary can follow a template for a meeting, lecture,
  doctor's visit or call, which you can edit. A task you already have open joins it instead of
  repeating, and a near repeat waits in the review inbox ([duplicate tasks](docs/explanation/features.md#duplicate-tasks)).
- **People and your own voice.** It learns your voice, groups other voices, keeps facts about the people you talk to,
  and keeps the TV and phone calls out of them.
- **Search and Ask** over everything, in Ukrainian and English, plus a daily digest and briefs before calendar events.
  With an embeddings model and pgvector they also find by meaning, not only by the words you said
  ([vector search](docs/reference/configuration.md#vector-search)).
- **Webhooks and MCP.** Your other tools hear about new conversations, tasks and memories; AI agents read it all over
  MCP (Model Context Protocol, how AI tools read data) with 19 read tools and 3 that write.
- **Usage and a budget.** Each transcription request is priced by a table you can edit, `GET /api/v1/usage` shows
  the cost per day, the month so far and its forecast, and past a monthly budget batches go to a free engine and are
  marked to transcribe again, never dropped ([usage and budget](docs/specs/usage.md)).
- **Nothing is lost.** Audio the pendant stored while the phone was away arrives later at the time it was recorded, and
  an Omi export imports in one call. Nytka's own export reads back in, to restore a server or move to a new one
  ([restore](docs/how-to/install.md#restore-a-nytka-export)).

Not here: an iOS app, a hosted version for people who do not self-host, and OAuth sign-in for MCP clients. What each
milestone adds, and what comes next, is in the [roadmap](ROADMAP.md).

> [!WARNING]
> Nytka records the people around the wearer. You are responsible for following the recording and privacy laws where
> you use it. Nytka is an independent project, not affiliated with or endorsed by Based Hardware; "Omi" is a trademark
> of its owner.

## Quick start

On a Linux or macOS host with Docker. This writes `./nytka` with a generated admin token and Postgres password, and
starts Postgres, the server, a local speech-to-text server and a local language model, so it needs no account and no
API key. Local models are slower and less accurate than a hosted provider.

```bash
curl -fsSL https://raw.githubusercontent.com/nytka-app/server/main/scripts/install.sh | bash
curl http://127.0.0.1:8080/healthz
```

`healthz` answers `{"status":"healthy"}`. Then give the phone an HTTPS address and pair the app:
[Install the server](docs/how-to/install.md) walks through it, and through a hosted transcription account such as
Groq, step by step, in about 15 minutes.

To build from source instead: .NET 10 SDK and a Docker daemon (the tests start Postgres through Testcontainers).

```bash
dotnet build
dotnet test
```

## How it works

The app uploads the pendant's Opus audio in chunks of about 30 seconds. A processing run drops silence, stores the
speech and queues transcription; a conversation ends after two minutes without speech. Jobs run in three lanes so a
slow model or webhook receiver never delays transcription: audio, AI, and hooks.

The invariant that matters: **times are capture times.** The pendant stops sending in silence and Bluetooth drops
frames, so the server never turns a sample count into a time; audio pulled from the pendant's own storage carries its
recording times, and conversations form by them, not by arrival. Each processing run commits in one transaction, so a
crash repeats work and never loses or duplicates it. [Architecture](docs/guide/architecture.md) has the detail.

## Numbers

| | Value | Source |
|---|---|---|
| HTTP API routes | 122 | rows of the table in [API](docs/reference/api.md#api) |
| MCP tools | 22 (19 read, 3 write) | [MCP](docs/reference/api.md#mcp) |
| Database migrations | 66 | `db/migrations/` |
| Test methods | 1,904 | `[Fact]` and `[Theory]` in `tests/` |

## Docs

- [Install the server](docs/how-to/install.md): the 15-minute install, import from Omi, restoring a Nytka export, transcript and audio files
- [Configuration](docs/reference/configuration.md): every setting, tokens and scopes, QR pairing, transcription and
  language-model endpoints
- [HTTP API, webhooks and MCP](docs/reference/api.md): every route, webhook events and signing, the MCP tools
- [What Nytka does with a conversation](docs/explanation/features.md): your voice, people, tags, speech kinds,
  review, tasks, memories, export, digests, calendar, search, Ask
- [Record from a browser](docs/how-to/web-recorder.md): the `/record/` page, any browser as a recorder, installable, with an offline queue
- [Run and maintain the server](docs/how-to/operations.md): what it stores, upgrading, offline sync, the no-loss
  wear test, testing without a pendant, building from source
- [Guide](docs/guide/index.md): the short guide the site publishes · [Vision](docs/vision.md) · specs per version in
  [docs/specs/](docs/specs/) · build plans in [docs/plans/](docs/plans/)
- [Roadmap](ROADMAP.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md)

---

<sub>[Apache-2.0](LICENSE) · [Notice](NOTICE).</sub>
