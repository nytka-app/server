set local lock_timeout = '5s';

-- docs/specs/usage.md. A request whose engine has no price (not in stt.prices, not in the shared table) costs UNKNOWN, not 0:
-- its cost_usd is null, and every sum skips it.
-- squawk-ignore ban-drop-not-null
alter table transcription_usage alter column cost_usd drop not null;

-- The last price table the server fetched from prices.sourceUrl, one row, kept with its fetch time: a failed fetch prices from
-- it and the usage view shows its age. Never seeded: with no source and no copy an engine's price is unknown.
create table price_copy (
    id         boolean     primary key default true check (id),
    body       text        not null,
    fetched_at timestamptz not null
);
