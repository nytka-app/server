using Dapper;
using Npgsql;

namespace Nytka.Storage;

/// <summary>The last price table fetched from <c>prices.sourceUrl</c> and when (docs/specs/usage.md); one row, never seeded.</summary>
public sealed record PriceCopy(string Body, DateTimeOffset FetchedAt);

public sealed class PriceCopyStore(NpgsqlDataSource dataSource)
{
    public async Task<PriceCopy?> GetAsync(CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        // timestamptz is read as DateTime (Kind Utc), as everywhere else in the storage layer.
        var row = await connection.QuerySingleOrDefaultAsync<(string Body, DateTime FetchedAt)>(new CommandDefinition(
            "select body as Body, fetched_at as FetchedAt from price_copy", cancellationToken: ct));
        return row.Body is null ? null : new PriceCopy(row.Body, new DateTimeOffset(DateTime.SpecifyKind(row.FetchedAt, DateTimeKind.Utc)));
    }

    public async Task SaveAsync(string body, DateTimeOffset fetchedAt, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into price_copy (id, body, fetched_at) values (true, @body, @fetchedAt)
            on conflict (id) do update set body = excluded.body, fetched_at = excluded.fetched_at
            """,
            new { body, fetchedAt }, cancellationToken: ct));
    }
}
