---
title: "Troubleshooting"
description: "Fix the common failures of the Nytka server: a stack that will not start, a refused token, a failing transcription or language model, search and webhooks."
order: 8
section: "Guides"
---

Each entry gives what you see, why, and the fix. The server never logs audio, transcript text or
tokens, and its error messages are fixed sentences, so a message here is the whole message. Start
with `docker compose logs server`, and with `GET /api/v1/status` once the server is up
([quickstart](quickstart.md#4-read-the-status)).

## `docker compose up` stops with "set POSTGRES_PASSWORD in .env"

Compose refuses to start when a required variable is empty. The messages come from
[`docker-compose.yml`](../../docker-compose.yml): `set POSTGRES_PASSWORD in .env`,
`set Nytka__AdminToken in .env (32+ characters: openssl rand -hex 24)` and
`set Nytka__Stt__Url in .env`.

Fill the named variable in `.env`, in the folder where you run Compose, and start again. The steps
are in [the quickstart](quickstart.md#2-fill-in-env).

## The server exits with "Nytka__AdminToken must be at least 32 characters."

The admin token is too short. Generate one with `openssl rand -hex 24`, put it in `.env` as
`Nytka__AdminToken`, then run `docker compose up -d`. The same token is what you enter in the
Android app.

## The server exits with "ConnectionStrings__Postgres is required."

You started the server outside Compose, for example with `dotnet run --project src/Nytka.Server`,
without a database connection string. Set `ConnectionStrings__Postgres`, `Nytka__AdminToken` and
`Nytka__Stt__Url` first. With Compose the file sets the connection string for you.

## `curl http://127.0.0.1:8080/healthz` does not answer

The server listens on `127.0.0.1:8080` only, unless you set `NYTKA_BIND` or `NYTKA_PORT`. Run the
check on the machine that runs Compose, or from another machine through your HTTPS address. If the
container is up but the check fails, `docker compose ps` shows whether the database is healthy, and
`docker compose logs server` shows why the server did not start. `healthz` is the only route that
needs no token.

## A request answers 401 "Missing or wrong token."

The `Authorization: Bearer <token>` header is missing, or the token is unknown or revoked. The
`Nytka__AdminToken` from `.env` always works. A token you made for a client stops working when you
revoke it. See [tokens and scopes](configuration.md#tokens-and-scopes).

## A request answers 403 "This token's scope does not allow this request."

The token is valid but its scope is `read`, and the route needs `admin`. The Android app needs an
`admin` token. A `read` token may call `/mcp`, `POST /api/v1/ask` and the `GET` routes marked `read`.

## An MCP client gets 401, 403 or 405

The endpoint takes `POST` only, so `GET` and `DELETE` answer `405`. A request with an `Origin`
header gets `403`, because a browser always sends one: call the endpoint from a program, not from a
web page. A missing or revoked token gets `401`. The full rules are in
[MCP reference](mcp.md#endpoint-rules).

## Nothing appears under Conversations

Work back from the server:

1. `GET /api/v1/status` with the admin token. `pendingChunks` above zero with an old
   `oldestPendingAt` means audio arrived but is not processed. `lastError` names the cause.
2. If `lastError` is empty and `pendingChunks` is zero, the app has not uploaded. Check its status
   card ("Server: Last upload") in [Install the Android app](android-app.md#check-that-it-works).
3. A conversation appears only after the silence gap, two minutes by default.

## Status says "The transcription endpoint answered 401."

The transcription endpoint refused the key. The number is the HTTP status the endpoint returned.
`401` points at the key; any other number points at `Nytka__Stt__Url` or `Nytka__Stt__Model`.
Fix `.env`, then run
`docker compose up -d`. The endpoint must support `response_format=verbose_json`
([quickstart](quickstart.md#before-you-start)). The settings are under
[transcription endpoints](../reference/configuration.md#transcription-endpoints).

## Status says the transcription endpoint answered with invalid JSON

The message is "The transcription endpoint answered with invalid JSON." or "The transcription
endpoint answered with JSON that is not an object." The URL points at something that is not a
transcription API, such as a web page or a proxy error page. Check `Nytka__Stt__Url` against your
provider's documentation. For Soniox the messages start with "Soniox".

## Audio was not transcribed while the endpoint was down

A batch the endpoint refuses three times in a row is marked failed, and it keeps its audio. The
server tries it again on its own after 1, 2, 4, 8 and 16 hours. After you fix the cause, retry all
of them at once:

```bash title="Retry failed batches"
curl -X POST -H "Authorization: Bearer $NYTKA_ADMIN_TOKEN" https://<address>/api/v1/transcriptions/retry
```

It answers `{ "queued": <n> }`. A batch whose audio was already deleted cannot be retried. Speech
audio is kept for `Nytka__Audio__RetentionDays`, 14 by default
([retry rules](../reference/configuration.md#transcription-endpoints)).

## Conversations have no title or summary

Titles, summaries, tasks and memories need a language model, and the server works without one. A
conversation shows `aiStatus: none` until you set one
([language model](configuration.md#language-model)). Summaries also appear only after a
conversation has closed.

Calls that need a model answer `409` with "The language model is not configured." when none is set.

## A conversation shows `aiStatus: failed`

`aiMessage` holds a one-sentence reason. The ones the server produces:

- "The language model endpoint answered 429." or any other number: the endpoint returned that HTTP
  status. A 4xx other than 429, such as a wrong key or an unknown model, fails at once. Other
  failures are tried three times, then again an hour later, three rounds at most.
- "The language model endpoint did not answer in time." The model is slow or overloaded.
- "The language model endpoint could not be reached." The base URL is wrong, or the container cannot
  reach it. From inside Compose, `localhost` is the container itself, not your machine.
- "The language model endpoint answered with invalid JSON." or "...with JSON that does not match the
  schema." The model did not follow the requested output format.
- "The conversation is too long to summarize."

Fix the setting, then run `POST /api/v1/conversations/{id}/enrich` (in the app, the menu, then
Regenerate summary). It queues a run at once and resets the failure count. It answers `409` while
the conversation is still open ("The conversation is still open."). The full behavior is under
[the language model](../reference/configuration.md#the-language-model).

## A setting I changed in the app does not stick, or `.env` seems ignored

Settings resolve as environment, then the settings table, then the default. A variable set in `.env`,
even to its default, locks that setting, so the app cannot change it. An empty variable counts as
unset. Comment the variable out to edit it in the app
([how settings resolve](configuration.md#how-settings-resolve)).

A new variable also needs to be in your Compose file. Compose passes each variable by name, so a
Compose file from an older release does not pass newer ones. Download the current file and merge
your changes ([upgrading](../how-to/operations.md#upgrading)).

## Search misses Ukrainian word forms

The default `Nytka__Search__Dictionary=simple` matches Cyrillic words exactly or by prefix. The
`uk_hunspell` dictionary is an extra download:

```bash title="Fetch the Ukrainian dictionary"
scripts/fetch-uk-dictionary.sh --accept-licence
```

If you set `uk_hunspell` without the files, the server logs "Search: search.dictionary is
uk_hunspell but the dictionary is not loaded (uk_ua.dict and uk_ua.affix are missing from
tsearch_data); Cyrillic words match exactly." Search keeps working with exact matches, and writes
are not affected. See [search and calendar](configuration.md#search-and-calendar).

## A webhook receiver gets no events, or a delivery is `failed`

A delivery is one `POST` with a 10-second timeout, and redirects are not followed. Any `2xx`
succeeds. Anything else, a timeout or a refused connection is tried again after 1 minute, 5 minutes,
30 minutes, 2 hours and 12 hours, six attempts in all, and then ends `failed`. The log shows the
status and a short error such as "HTTP 500" or "timeout", never the response body:

```bash title="Read the delivery log"
curl -H "Authorization: Bearer $NYTKA_ADMIN_TOKEN" "https://<address>/api/v1/webhooks/<id>/deliveries?limit=10"
```

Make the receiver answer `2xx` quickly and do its work afterwards. To check the signature, see
`Nytka-Signature` in the [API reference](../reference/api.md).

## The phone says "This server needs an update"

A newer app calls a screen the server does not have. Upgrade the server image
([upgrading](../how-to/operations.md#upgrading)). An older app keeps working against a newer server.

## The app says the pendant's firmware needs an update

Nytka checks the audio codec when the pendant connects. Use consumer firmware 3.0.x. Offline sync
needs 3.0.20 or later; live capture works without it. Updating the firmware needs the official Omi
app ([Install the Android app](android-app.md#what-you-need)).

## Report a problem

Open an issue at <https://github.com/nytka-app/server/issues/new/choose>. The forms are **Bug
report** and **Feature request**. Include:

- the server version (`serverVersion` from `GET /api/v1/info`, or your `NYTKA_VERSION`) and the app
  version;
- your OS, and how you run the server;
- what you ran and what you expected;
- the output of `docker compose logs server` and `GET /api/v1/status`, with tokens and keys removed.

Do not attach audio or transcripts of real people. Report a security problem privately through the
[advisory form](https://github.com/nytka-app/server/security/advisories/new), never in a public
issue.
