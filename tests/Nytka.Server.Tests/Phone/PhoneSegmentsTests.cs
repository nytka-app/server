using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Nytka.Server.Jobs;
using Nytka.Storage;

namespace Nytka.Server.Tests.Phone;

public sealed class PhoneSegmentsTests(PostgresFixture db) : IAsyncLifetime, IClassFixture<PostgresFixture>
{
    private static readonly DateTimeOffset T0 = new(2026, 9, 29, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Session = Guid.Parse("5b0d3f0e-0000-4000-8000-000000000001");

    private readonly NytkaApiFactory _factory = new(db);

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    private HttpClient Admin => _factory.CreateAuthorizedClient();

    private static object Item(Guid id, DateTimeOffset start, double seconds = 4, string text = "hello there") => new
    {
        id, startedAt = start.ToString("O"), endedAt = start.AddSeconds(seconds).ToString("O"), text, engine = "phone:parakeet", language = "uk",
    };

    private static Task<HttpResponseMessage> Post(HttpClient client, Guid session, params object[] items) =>
        client.PostAsJsonAsync("/api/v1/segments", new { sessionId = session, items });

    private sealed record ConversationRow(Guid Id, string Source, string Status, DateTime StartedAt, DateTime EndedAt);

    private Task<List<ConversationRow>> Conversations() => db.QueryAsync<ConversationRow>(
        "select id as Id, source as Source, status as Status, started_at as StartedAt, ended_at as EndedAt from conversations order by started_at");

    private static async Task<JsonElement> Json(HttpResponseMessage response) => await response.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Ingest_stores_a_segment_as_text_in_a_phone_conversation()
    {
        var response = await Post(Admin, Session, Item(Guid.NewGuid(), T0));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var body = await Json(response);
        Assert.Equal((1, 0), (body.GetProperty("accepted").GetInt32(), body.GetProperty("skipped").GetInt32()));
        var conversation = Assert.Single(await Conversations());
        Assert.Equal("phone", conversation.Source);
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from segments where batch_id is null and text = 'hello there'"));
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from phone_segments where engine = 'phone:parakeet' and language = 'uk'"));
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from capture_sessions where id = @Session and processed_through_at is null", new { Session }));
        Assert.Equal(0, await db.ScalarAsync<long>("select count(*) from audio_chunks"));
    }

    [Fact]
    public async Task A_repeated_id_is_skipped_and_answers_200()
    {
        var id = Guid.NewGuid();
        await Post(Admin, Session, Item(id, T0));

        var again = await Post(Admin, Session, Item(id, T0));

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var body = await Json(again);
        Assert.Equal((0, 1), (body.GetProperty("accepted").GetInt32(), body.GetProperty("skipped").GetInt32()));
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from segments"));
    }

    [Fact]
    public async Task A_mixed_retry_stores_only_the_new_items_with_202()
    {
        var first = Guid.NewGuid();
        await Post(Admin, Session, Item(first, T0));

        var retry = await Post(Admin, Session, Item(first, T0), Item(Guid.NewGuid(), T0.AddSeconds(10), text: "and another"));

        Assert.Equal(HttpStatusCode.Accepted, retry.StatusCode);
        var body = await Json(retry);
        Assert.Equal((1, 1), (body.GetProperty("accepted").GetInt32(), body.GetProperty("skipped").GetInt32()));
    }

    [Fact]
    public async Task The_same_id_with_other_text_or_times_is_409_and_stores_nothing_of_the_request()
    {
        var id = Guid.NewGuid();
        await Post(Admin, Session, Item(id, T0));

        var otherText = await Post(Admin, Session, Item(Guid.NewGuid(), T0.AddSeconds(30)), Item(id, T0, text: "changed"));
        var otherTimes = await Post(Admin, Session, Item(id, T0.AddSeconds(1)));

        Assert.Equal(HttpStatusCode.Conflict, otherText.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, otherTimes.StatusCode);
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from segments"));
    }

    public static TheoryData<string, string> BadItems => new()
    {
        { """{"id":"nope","startedAt":"2026-09-29T09:00:00Z","endedAt":"2026-09-29T09:00:04Z","text":"x","engine":"phone:p"}""", "items[1].id" },
        { """{"id":"9d1f6c2e-1111-4111-8111-000000000001","startedAt":"later","endedAt":"2026-09-29T09:00:04Z","text":"x","engine":"phone:p"}""", "items[1].startedAt" },
        { """{"id":"9d1f6c2e-1111-4111-8111-000000000001","startedAt":"2026-09-29T09:00:04Z","endedAt":"2026-09-29T09:00:04Z","text":"x","engine":"phone:p"}""", "items[1].endedAt" },
        { """{"id":"9d1f6c2e-1111-4111-8111-000000000001","startedAt":"2026-09-29T09:00:00Z","endedAt":"2026-09-29T11:00:00Z","text":"x","engine":"phone:p"}""", "items[1].endedAt" },
        { """{"id":"9d1f6c2e-1111-4111-8111-000000000001","startedAt":"2026-09-29T09:00:00Z","endedAt":"2026-09-29T09:00:04Z","text":"   ","engine":"phone:p"}""", "items[1].text" },
        { """{"id":"9d1f6c2e-1111-4111-8111-000000000001","startedAt":"2026-09-29T09:00:00Z","endedAt":"2026-09-29T09:00:04Z","engine":"phone:p"}""", "items[1].text" },
        { """{"id":"9d1f6c2e-1111-4111-8111-000000000001","startedAt":"2026-09-29T09:00:00Z","endedAt":"2026-09-29T09:00:04Z","text":"x","engine":"parakeet"}""", "items[1].engine" },
        { """{"id":"9d1f6c2e-1111-4111-8111-000000000001","startedAt":"2026-09-29T09:00:00Z","endedAt":"2026-09-29T09:00:04Z","text":"x","engine":"phone:p","language":"ukr"}""", "items[1].language" },
    };

    [Theory]
    [MemberData(nameof(BadItems))]
    public async Task A_malformed_item_is_400_naming_the_field_and_nothing_is_stored(string item, string field)
    {
        var good = JsonSerializer.Serialize(Item(Guid.NewGuid(), T0));
        var request = new StringContent($$"""{"sessionId":"{{Session}}","items":[{{good}},{{item}}]}""", Encoding.UTF8, "application/json");

        var response = await Admin.PostAsync("/api/v1/segments", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await Json(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty(field, out _), $"expected an error for {field}");
        Assert.DoesNotContain("x\"", errors.ToString(), StringComparison.Ordinal);
        Assert.Equal(0, await db.ScalarAsync<long>("select count(*) from segments"));
    }

    [Theory]
    [InlineData("""{"sessionId":"nope","items":[]}""", "sessionId")]
    [InlineData("""{"items":[]}""", "sessionId")]
    [InlineData("""{"sessionId":"5b0d3f0e-0000-4000-8000-000000000001"}""", "items")]
    [InlineData("""{"sessionId":"5b0d3f0e-0000-4000-8000-000000000001","items":[]}""", "items")]
    [InlineData("""[1]""", "body")]
    [InlineData("""{not json""", "body")]
    public async Task A_malformed_body_is_400_naming_the_field(string json, string field)
    {
        var response = await Admin.PostAsync("/api/v1/segments", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await Json(response)).GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task More_than_200_items_is_400()
    {
        var items = Enumerable.Range(0, 201).Select(i => Item(Guid.NewGuid(), T0.AddSeconds(i * 5))).ToArray();

        var response = await Post(Admin, Session, items);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_body_over_512_KiB_is_413()
    {
        var response = await Admin.PostAsync("/api/v1/segments", new StringContent(new string(' ', 512 * 1024 + 1), Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Ingest_needs_an_admin_token_like_chunk_upload()
    {
        var anonymous = _factory.CreateClient();
        var read = _factory.CreateClientWithScope("read");
        var admin = _factory.CreateClientWithScope("admin");
        var item = Item(Guid.NewGuid(), T0);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(anonymous, Session, item)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(read, Session, item)).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await Post(admin, Session, item)).StatusCode);
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from segments"));
    }

    [Fact]
    public async Task Segments_less_than_the_gap_apart_share_a_conversation_and_more_than_the_gap_open_two()
    {
        var gap = TimeSpan.FromMinutes(2);

        // One request: a, b close together, c past the gap.
        await Post(
            Admin, Session,
            Item(Guid.NewGuid(), T0), Item(Guid.NewGuid(), T0.AddSeconds(30)), Item(Guid.NewGuid(), T0.AddSeconds(4) + gap + TimeSpan.FromSeconds(31)));

        var rows = await Conversations();
        Assert.Equal(2, rows.Count);
        Assert.Equal(2, await db.ScalarAsync<long>("select count(*) from segments where conversation_id = @id", new { id = rows[0].Id }));
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from segments where conversation_id = @id", new { id = rows[1].Id }));

        // A later request lands by capture time, not arrival: a segment inside the first stretch joins it.
        await Post(Admin, Session, Item(Guid.NewGuid(), T0.AddSeconds(10)));
        Assert.Equal(2, (await Conversations()).Count);
        Assert.Equal(3, await db.ScalarAsync<long>("select count(*) from segments where conversation_id = @id", new { id = rows[0].Id }));
    }

    [Fact]
    public async Task A_pendant_batch_between_two_phone_segments_joins_them_into_one_conversation()
    {
        var gap = TimeSpan.FromMinutes(2);
        var early = Item(Guid.NewGuid(), T0);
        var late = Item(Guid.NewGuid(), T0.AddMinutes(5));
        await Post(Admin, Session, early);
        await Post(Admin, Session, late);
        Assert.Equal(2, (await Conversations()).Count);

        // The pendant's audio, captured between them and uploaded late, bridges both stretches.
        await using (var connection = await db.DataSource.OpenConnectionAsync())
        await using (var transaction = await connection.BeginTransactionAsync())
        {
            await _factory.Get<ConversationStore>().AssignAsync(
                connection, transaction, T0.AddSeconds(3), T0.AddMinutes(5).AddSeconds(1), gap, _factory.Time.GetUtcNow(), default);
            await transaction.CommitAsync();
        }

        var only = Assert.Single(await Conversations());
        Assert.Equal(2, await db.ScalarAsync<long>("select count(*) from segments where conversation_id = @id", new { id = only.Id }));

        // A new phone segment inside that range joins the merged conversation.
        await Post(Admin, Session, Item(Guid.NewGuid(), T0.AddMinutes(2)));
        Assert.Single(await Conversations());
        Assert.Equal(3, await db.ScalarAsync<long>("select count(*) from segments where conversation_id = @id", new { id = only.Id }));
    }

    [Fact]
    public async Task A_phone_segment_next_to_a_pendant_conversation_joins_it_and_an_import_never_matches()
    {
        await db.ExecuteAsync(
            """
            insert into conversations (id, started_at, ended_at, status, source, created_at, updated_at)
            values (@pendant, @T0, @end, 'open', 'nytka', now(), now()),
                   (@imported, @T0, @end, 'closed', 'import', now(), now())
            """,
            new { pendant = Guid.NewGuid(), imported = Guid.NewGuid(), T0, end = T0.AddMinutes(1) });

        await Post(Admin, Session, Item(Guid.NewGuid(), T0.AddMinutes(1).AddSeconds(30)));

        var rows = await Conversations();
        Assert.Equal(2, rows.Count);
        var pendant = rows.Single(r => r.Source == "nytka");
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from segments where conversation_id = @id", new { id = pendant.Id }));
        Assert.Equal(0, await db.ScalarAsync<long>("select count(*) from segments s join conversations c on c.id = s.conversation_id where c.source = 'import'"));
    }

    [Fact]
    public async Task Deleting_a_phone_conversation_leaves_no_phone_segments_or_segments()
    {
        await Post(Admin, Session, Item(Guid.NewGuid(), T0), Item(Guid.NewGuid(), T0.AddSeconds(10)));
        var conversation = Assert.Single(await Conversations());

        var deleted = await Admin.DeleteAsync($"/api/v1/conversations/{conversation.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(0, await db.ScalarAsync<long>("select count(*) from phone_segments"));
        Assert.Equal(0, await db.ScalarAsync<long>("select count(*) from segments"));
    }

    [Fact]
    public async Task A_phone_conversation_reads_through_the_api_and_the_job_lanes_run_clean()
    {
        await Post(Admin, Session, Item(Guid.NewGuid(), T0, text: "Buy oat milk on the way home."));
        var conversation = Assert.Single(await Conversations());
        _factory.Time.Advance(TimeSpan.FromHours(2));

        await _factory.Get<Scheduler>().TickAsync(default);
        await _factory.RunJobsAsync();

        var detail = await Admin.GetFromJsonAsync<JsonElement>($"/api/v1/conversations/{conversation.Id}");
        Assert.Equal("phone", detail.GetProperty("source").GetString());
        Assert.Equal("Buy oat milk on the way home.", detail.GetProperty("segments")[0].GetProperty("text").GetString());
        Assert.Equal(0, await db.ScalarAsync<long>("select count(*) from jobs where last_error is not null"));
    }

    [Fact]
    public async Task Info_lists_phone_segments()
    {
        var info = await Admin.GetFromJsonAsync<JsonElement>("/api/v1/info");

        Assert.Contains("phone-segments", info.GetProperty("features").EnumerateArray().Select(f => f.GetString()));
    }

    [Fact]
    public async Task A_conflict_or_validation_error_never_echoes_the_text()
    {
        var secret = "the-private-sentence";
        var id = Guid.NewGuid();
        await Post(Admin, Session, Item(id, T0, text: secret));

        var conflict = await Post(Admin, Session, Item(id, T0, text: secret + "!"));

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.DoesNotContain(secret, await conflict.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }
}
