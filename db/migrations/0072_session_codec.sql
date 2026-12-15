set local lock_timeout = '5s';

-- docs/specs/multi-device.md, step 2. The codec of a capture session's chunks (Nytka.Audio Codecs: 21 Opus, 40 LC3): a chunk
-- row loses its body once processed, so the header byte cannot answer "one codec per session" afterwards. Sessions stored
-- before this column are Opus, the only codec that was ever accepted. A constant default adds the column without a rewrite.
alter table capture_sessions add column codec smallint not null default 21;
