-- Phone segments (docs/specs/phone-recorder.md): text the Android app transcribed on the phone, with no audio on
-- the server. A phone segment is a row in segments (batch_id null, as for imports) so search, export, the MCP
-- tools and enrichment read it unchanged; phone_segments is the idempotency ledger that maps the client's id to it.
set local lock_timeout = '5s';

-- A conversation created by the phone endpoint has source 'phone'; AssignAsync merges 'nytka' and 'phone' by time.
-- squawk-ignore ban-drop-constraint
-- The check is replaced by a wider one in the next statement; the table is small and the migration runs in one transaction.
alter table conversations drop constraint conversations_source_check;
-- squawk-ignore constraint-missing-not-valid
alter table conversations add constraint conversations_source_check check (source in ('nytka', 'omi', 'import', 'phone'));

create table phone_segments (
    id          uuid        primary key,
    session_id  uuid        not null references capture_sessions (id) on delete cascade,
    segment_id  bigint      not null unique references segments (id) on delete cascade,
    engine      text        not null,
    language    text        null,
    received_at timestamptz not null
);

-- squawk-ignore require-concurrent-index-creation
create index phone_segments_session on phone_segments (session_id);
