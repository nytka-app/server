# Nytka server

Self-hosted server for the Nytka app: takes Opus chunks from the app, drops silence with Silero VAD,
sends speech to an OpenAI-compatible transcription endpoint and serves conversations over HTTP API
v1. It also asks an OpenAI-compatible chat endpoint for titles, summaries, tasks and memories,
indexes text for full-text search, delivers webhooks and serves an MCP endpoint (19 read tools, 3 write tools behind an `admin` token). The whole
picture: `docs/vision.md`; what each version must do: `docs/specs/v0.1.md` to `v0.4.md`; how v0.1
was built: `docs/plans/`.

## Stack

.NET 10 · ASP.NET Core minimal APIs · Postgres 17 · Dapper · DbUp (through Switchknife.Migrations) · Concentus (Opus) · ONNX
Runtime with Silero VAD · ModelContextProtocol SDK · Serilog · xUnit, Testcontainers,
WebApplicationFactory, FakeTimeProvider.

## Commands

```bash
dotnet build
dotnet test                              # needs a Docker daemon for Nytka.Server.Tests
dotnet test tests/Nytka.Audio.Tests      # no Docker
scripts/fetch-uk-dictionary.sh --accept-licence   # fills tsearch_data/; the dictionary tests skip without it
NYTKA_REQUIRE_DICTIONARY=1 dotnet test   # as CI runs it: a missing dictionary fails instead of skipping
scripts/fetch-speaker-model.sh           # TitaNet-small into src/Nytka.Audio/Models/ (before the build); voice tests skip without it
NYTKA_REQUIRE_SPEAKER_MODEL=1 dotnet test   # as CI runs it: a missing speaker model fails instead of skipping
scripts/fetch-liblc3.sh                  # builds liblc3 (git + a C compiler) into src/Nytka.Audio/Native/; LC3 tests skip without it
NYTKA_REQUIRE_LC3=1 dotnet test          # as CI runs it: a missing liblc3 fails instead of skipping
dotnet run --project src/Nytka.Server    # needs ConnectionStrings__Postgres, Nytka__AdminToken, Nytka__Stt__Url
dotnet run --project src/Nytka.Replay -- --server http://127.0.0.1:8080 --wav speech.wav
docker compose up -d --build
agent-checks check        # fast diff checks (https://github.com/Egoushka/agent-checks); also runs in .githooks/pre-commit when installed
```

Dev builds skip the Roslyn analyzers when `DOTNET_FAST_COMPILE=1` (the devbox `dotnet` shim sets it outside CI); `DOTNET_FAST_COMPILE=0 dotnet build` runs them locally. CI always runs them.

## Architecture invariants

1. **Times are capture times.** The pendant stops sending in silence and Bluetooth drops frames, so
   a sample index never converts to a time by dividing by the sample rate. `Timeline` and
   `OffsetMap` do every conversion. Audio the app pulls from the pendant's storage carries its
   capture times too, and conversations form by them, not by arrival.
2. **One transaction per processing run.** A `process-session` run writes its batches, speech
   audio, `transcribe` jobs, the session's `processed_through_at` and the nulled chunk bodies in one
   transaction. A chunk keeps its body until the processed point passes its last frame, so a crash
   repeats work and never loses or duplicates it.
3. **Chunk rows outlive their audio.** A retried upload must find its row to answer `200`; retention
   deletes processed rows only after 7 days.
4. **One job at a time per lane.** `JobRunner` is the only consumer of `jobs`, with one runner per
   lane: `Audio` (v0.1's kinds, `rescore-voice`, `rematch-voice`, `group-voices`, `apply-speech`, `classify-speech`, `pick-labeling`,
   `recompute-events`, `build-tracks`, `name-tracks` and `rethink`; Silero is not thread-safe and transcription requests go out one at a
   time), `Ai` (`enrich-conversation`, `extract-memories`, `classify-memories`, `classify-conversations`, `make-digest`, `suggest-names`, `extract-person-facts`, `make-brief`, `tidy-tags`, `measure-quality`, `fold-topic`, `make-rollup`, `relate-conversation`, `link-speakers`) and `Hooks` (`deliver-webhook`, `sync-calendar`). A slow
   model or receiver never delays transcription. Dedupe keys keep one job per session, batch,
   conversation and delivery.
5. **Nothing sensitive in logs or errors.** No audio, no transcript text, no token, no response body
   from the transcription endpoint, the model or a webhook receiver. `TranscriptionException` carries
   the status code or a fixed sentence, because error messages land in logs and in
   `transcription_batches.error`; `LlmException` and delivery errors carry fixed sentences too.
6. **Real voices never enter this repository.** Tests use synthetic tones; recordings stay private.
7. **Events run in the caller's transaction.** `IEventPublisher` calls every subscriber with the
   change's connection, so a subscriber only writes rows and queues jobs, and a throw aborts the
   change. A delivery or an extraction job exists exactly when its change committed.
8. **Settings resolve as environment, table, default; an empty variable is unset.** API keys come
   only from the environment and never reach the database, a response or a log. A route needs an
   `admin` token unless it says `AllowRead()`; only `/healthz` needs none.
9. **Writes never evaluate the `nytka` search configuration.** Only `SearchDictionarySync` (the
   indexer) and search queries do, on `SearchStore`'s own pool of two connections, so a missing
   dictionary can fail indexing but never an insert.

## Conventions

- Nullable enabled, warnings as errors, code style enforced in the build.
- Dapper maps constructor parameters to column names: alias every column (`started_at as StartedAt`)
  and read `timestamptz` as `DateTime` (Npgsql returns `Kind = Utc`); writes may pass `DateTimeOffset`.
- A frame's length is its codec's (`Codecs`: Opus 20 ms, LC3 10 ms): never write 20 or 320 for "one frame"; read `Frame.DurationMs`, `Timeline.FrameMs` or `Codecs.Opus.*`. Playback and clips are Opus, so `OpusTranscoder` re-encodes other codecs.
- One SQL file per migration under `db/migrations/`, numbered, never edited once applied.
  CI lints each added migration with squawk (`.squawk.toml`); accept a finding on purpose with `-- squawk-ignore <rule>` and the reason.
- A setting is a `SettingDefinition` in a settings group. Its variable is `Nytka__` plus the key with
  each `.` as `__` and each part capitalized (`llm.baseUrl` is `Nytka__Llm__BaseUrl`). A new key or
  option needs its variable in `.env.example` (commented out) and in `docker-compose.yml` (empty
  default), or Compose never passes it on and the app cannot edit it.
- An endpoint, variable or MCP tool that changes gets its section in `docs/reference/` or `docs/explanation/` changed in the same PR (the README only when what it does changes).
- A squawk ignore comment must be the line directly above its statement; an explaining comment between them leaves the finding live. Put the reason above the ignore line.
- A test that needs a conversation to close (`ProcessSessionHandler`) must make the session idle first: `server.Time.Advance(61 s)`, `Get<Scheduler>().TickAsync(default)`, `RunJobsAsync()`; a session closes 60 s after its last chunk was received, not on the first run.
- A test on decoded audio from a native codec (liblc3) allows one sample of difference: its floating point may round the other way on another CPU.
- A release PR (bot-authored, only `CHANGELOG.md` and the manifest) has its `ci` and `dependabot-automerge` runs held as `action_required`: approve them with `gh api -X POST repos/nytka-app/server/actions/runs/<id>/approve`, then merge it by REST (`gh api -X PUT .../pulls/<n>/merge -f merge_method=squash`).
- Conventional commits; release-please turns them into releases. Every commit uses a GitHub noreply
  address; the `.githooks` hooks and `.private-terms` stay on.

## Landing
- This repo lands directly through the workspace landing service (`ws ship`, `land = true` in the workspace `repos.toml`): no PR, no rebase turn; GitHub `main` is the saved copy the service pushes after its check (the owner's token is an admin and bypasses the `build`/`secrets` required-check ruleset on that push). Workflow files, guard and secrets-policy paths and any database migration still go as a PR (a second reader is the point). Everything under `db/migrations/` is a PR.
- The check is the declared `fast_tier`: `dotnet build Nytka.slnx`, then `dotnet-fast.py --skip-docker --narrow 40` (the audio tests and the non-Docker server classes of the changed files; the service has no Docker, so the Postgres-backed server tests run on GitHub: `ci.yml` fires on the push to `main`).
- A landing fires what a PR merge did: `ci.yml` and `release.yml` (release-please opens or updates the release PR; merging that PR tags and builds the image). Landing never cuts a release by itself.
