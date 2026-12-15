using Dapper;
using Npgsql;

namespace Nytka.Storage;

/// <summary>One text segment the phone transcribed. Times are the phone's capture times, whole microseconds.</summary>
public sealed record PhoneSegment(Guid Id, DateTimeOffset StartedAt, DateTimeOffset EndedAt, string Text, string Engine, string? Language);

/// <summary>What a request did: how many items are new and how many were already held, or the first item whose id is held with other content.</summary>
public sealed record PhoneStoreResult(int Accepted, int Skipped, int? ConflictIndex);

/// <summary>
/// Stores the text segments of a phone session (docs/specs/phone-recorder.md). Each is a <c>segments</c> row with no batch,
/// so search, export and enrichment read it as they read any text; <c>phone_segments</c> remembers the client's id so a
/// retry is skipped. A request is one transaction: every new item is stored or none is.
/// </summary>
public sealed class PhoneSegmentStore(NpgsqlDataSource dataSource, ConversationStore conversations)
{
    public const string Source = "phone";

    /// <summary>Called inside the transaction for a conversation that absorbed others, so the caller can queue its AI run.</summary>
    public delegate Task MergedHook(NpgsqlConnection connection, NpgsqlTransaction transaction, Guid conversationId, CancellationToken ct);

    public async Task<PhoneStoreResult> StoreAsync(
        Guid sessionId, IReadOnlyList<PhoneSegment> items, TimeSpan gap, DateTimeOffset now, MergedHook? merged, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        var fresh = new List<PhoneSegment>();
        var seen = new Dictionary<Guid, PhoneSegment>();
        var skipped = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (seen.TryGetValue(item.Id, out var earlier))
            {
                if (!Same(earlier, item))
                {
                    return new PhoneStoreResult(0, 0, i);
                }

                skipped++;
                continue;
            }

            seen[item.Id] = item;
            var held = await connection.QuerySingleOrDefaultAsync<Held>(new CommandDefinition(
                """
                select s.started_at as StartedAt, s.ended_at as EndedAt, s.text as Text
                from phone_segments p join segments s on s.id = p.segment_id
                where p.id = @Id
                """,
                new { item.Id }, transaction, cancellationToken: ct));
            if (held is null)
            {
                fresh.Add(item);
            }
            else if (held.Text == item.Text && held.StartedAt == item.StartedAt.UtcDateTime && held.EndedAt == item.EndedAt.UtcDateTime)
            {
                skipped++;
            }
            else
            {
                return new PhoneStoreResult(0, 0, i);
            }
        }

        if (fresh.Count > 0)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                insert into capture_sessions (id, started_at, last_received_at)
                values (@sessionId, @startedAt, @now)
                on conflict (id) do update set started_at = least(capture_sessions.started_at, excluded.started_at),
                                               last_received_at = excluded.last_received_at
                """,
                new { sessionId, startedAt = fresh.Min(s => s.StartedAt), now }, transaction, cancellationToken: ct));

            foreach (var group in Group(fresh, gap))
            {
                var start = group.Min(s => s.StartedAt);
                var end = group.Max(s => s.EndedAt);
                var assignment = await conversations.AssignAsync(connection, transaction, start, end, gap, now, ct, Source);
                if (assignment.Merged && merged is not null)
                {
                    await merged(connection, transaction, assignment.Id, ct);
                }

                foreach (var item in group)
                {
                    var segmentId = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
                        """
                        insert into segments (conversation_id, started_at, ended_at, text)
                        values (@conversationId, @StartedAt, @EndedAt, @Text)
                        returning id
                        """,
                        new { conversationId = assignment.Id, item.StartedAt, item.EndedAt, item.Text }, transaction, cancellationToken: ct));
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        insert into phone_segments (id, session_id, segment_id, engine, language, received_at)
                        values (@Id, @sessionId, @segmentId, @Engine, @Language, @now)
                        """,
                        new { item.Id, sessionId, segmentId, item.Engine, item.Language, now }, transaction, cancellationToken: ct));
                }
            }
        }

        await transaction.CommitAsync(ct);
        return new PhoneStoreResult(fresh.Count, skipped, null);
    }

    /// <summary>
    /// Splits the items, by capture time, wherever the next one starts <paramref name="gap"/> or more after
    /// the talk so far ended: the rule <see cref="ConversationStore.AssignAsync"/> matches conversations by.
    /// </summary>
    internal static IEnumerable<List<PhoneSegment>> Group(IEnumerable<PhoneSegment> items, TimeSpan gap)
    {
        var group = new List<PhoneSegment>();
        var end = DateTimeOffset.MinValue;
        foreach (var item in items.OrderBy(s => s.StartedAt).ThenBy(s => s.EndedAt).ThenBy(s => s.Id))
        {
            if (group.Count > 0 && item.StartedAt - end >= gap)
            {
                yield return group;
                group = [];
            }

            group.Add(item);
            end = group.Count == 1 ? item.EndedAt : (item.EndedAt > end ? item.EndedAt : end);
        }

        if (group.Count > 0)
        {
            yield return group;
        }
    }

    private static bool Same(PhoneSegment a, PhoneSegment b) => a.Text == b.Text && a.StartedAt == b.StartedAt && a.EndedAt == b.EndedAt;

    private sealed record Held(DateTime StartedAt, DateTime EndedAt, string Text);
}
