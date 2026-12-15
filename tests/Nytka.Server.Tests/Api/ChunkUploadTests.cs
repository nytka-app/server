using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Nytka.Audio.Frames;

namespace Nytka.Server.Tests.Api;

public sealed class ChunkUploadTests(PostgresFixture db) : IAsyncLifetime, IClassFixture<PostgresFixture>
{
    private readonly NytkaApiFactory _factory = new(db);
    private readonly Guid _session = Guid.NewGuid();

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    private Task<HttpResponseMessage> Upload(uint firstSeq, int frames) =>
        _factory.CreateAuthorizedClient().PostAsync("/api/v1/chunks", TestChunks.Content(TestChunks.Build(_session, firstSeq, frames)));

    private async Task<long> Count(string sql)
    {
        await using var connection = await db.DataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<long>(sql);
    }

    [Fact]
    public async Task Refuses_a_reserved_codec_with_400_naming_it()
    {
        const byte codec = 50;
        var bytes = TestChunks.Build(_session, 0, 10);
        bytes[5] = codec;

        var response = await _factory.CreateAuthorizedClient().PostAsync("/api/v1/chunks", TestChunks.Content(bytes));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"Codec {codec}", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(0, await Count("select count(*) from audio_chunks"));
    }

    [Lc3Fact]
    public async Task Stores_an_lc3_chunk_and_its_session_keeps_the_codec()
    {
        var response = await _factory.CreateAuthorizedClient().PostAsync(
            "/api/v1/chunks", TestChunks.Content(TestChunks.Build(_session, 0, 10, codec: Codecs.Lc3.Value)));

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, await Count($"select count(*) from capture_sessions where id = '{_session}' and codec = 40"));
    }

    [Lc3Fact]
    public async Task A_session_uses_one_codec()
    {
        await Upload(0, 10);

        var response = await _factory.CreateAuthorizedClient().PostAsync(
            "/api/v1/chunks", TestChunks.Content(TestChunks.Build(_session, 10, 10, 1_759_100_000_200, Codecs.Lc3.Value)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("A capture session uses one codec.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(1, await Count("select count(*) from audio_chunks"));
    }

    [Fact]
    public async Task Stores_a_new_chunk()
    {
        var response = await Upload(0, 10);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(9, body.GetProperty("acceptedThroughSeq").GetInt64());
        Assert.Equal(1, await Count("select count(*) from audio_chunks where body is not null"));
        Assert.Equal(1, await Count("select count(*) from jobs where kind = 'process-session'"));
    }

    [Fact]
    public async Task Same_chunk_again_is_a_duplicate()
    {
        await Upload(0, 10);

        var response = await Upload(0, 10);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(9, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("acceptedThroughSeq").GetInt64());
        Assert.Equal(1, await Count("select count(*) from audio_chunks"));
        Assert.Equal(1, await Count("select count(*) from jobs"));
    }

    [Fact]
    public async Task Retry_after_processing_is_a_duplicate()
    {
        await Upload(0, 10);
        await using (var connection = await db.DataSource.OpenConnectionAsync())
        {
            await connection.ExecuteAsync("update audio_chunks set body = null, processed_at = now()");
        }

        var response = await Upload(0, 10);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, await Count("select count(*) from audio_chunks where body is not null"));
    }

    [Fact]
    public async Task Overlapping_chunk_is_a_conflict()
    {
        await Upload(0, 10);

        Assert.Equal(HttpStatusCode.Conflict, (await Upload(5, 10)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Upload(0, 5)).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await Upload(10, 10)).StatusCode);
    }

    [Fact]
    public async Task Malformed_chunk_is_rejected()
    {
        var garbage = Enumerable.Repeat((byte)'x', 40).ToArray(); // header-sized, wrong magic
        var response = await _factory.CreateAuthorizedClient()
            .PostAsync("/api/v1/chunks", TestChunks.Content(garbage));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("NYTK", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Oversized_chunk_is_rejected()
    {
        var response = await _factory.CreateAuthorizedClient()
            .PostAsync("/api/v1/chunks", TestChunks.Content(new byte[600 * 1024]));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Chunks_need_a_token()
    {
        var response = await _factory.CreateClient()
            .PostAsync("/api/v1/chunks", TestChunks.Content(TestChunks.Build(_session, 0, 1)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
