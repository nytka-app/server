using System.Net;
using System.Net.Http.Headers;
using Nytka.Audio.Frames;
using Nytka.Server.Jobs;

namespace Nytka.Server.Tests.Api;

/// <summary>
/// The chunk that the browser recorder's encoder writes (tests/web-recorder produces
/// tests/fixtures/web-recorder/chunk.bin) is one the server takes into a conversation; its page is covered by
/// <see cref="WebRecorderPageTests"/>.
/// </summary>
public sealed class WebRecorderTests(PostgresFixture db) : IAsyncLifetime, IClassFixture<PostgresFixture>
{
    private readonly NytkaApiFactory _server = new(db);

    public Task InitializeAsync() => db.ResetAsync();

    public Task DisposeAsync()
    {
        _server.Dispose();
        return Task.CompletedTask;
    }

    private static byte[] Fixture(string name)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "tests", "fixtures", "web-recorder", name);
            if (File.Exists(path))
            {
                return File.ReadAllBytes(path);
            }
        }

        throw new FileNotFoundException(name);
    }

    [Fact]
    public async Task The_api_still_needs_a_token()
    {
        var response = await _server.CreateClient().PostAsync("/api/v1/chunks", new ByteArrayContent(Fixture("chunk.bin")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_chunk_written_by_the_browser_encoder_becomes_a_conversation()
    {
        var bytes = Fixture("chunk.bin");
        Assert.Equal(350, ChunkFormat.Read(bytes).Frames.Count); // 6 s of tone and 1 s of silence, as the browser's gate sends them
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(ChunkFormat.MediaType);

        var response = await _server.CreateAuthorizedClient().PostAsync("/api/v1/chunks", content);
        await _server.RunJobsAsync();

        // The second of silence is shorter than the pause that closes a batch by itself, and the chunk arrived just now:
        // the batch closes when the session goes idle.
        _server.Time.Advance(TimeSpan.FromSeconds(61));
        await _server.Get<Scheduler>().TickAsync(default);
        await _server.RunJobsAsync();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from conversations"));
        Assert.Equal(1, await db.ScalarAsync<long>("select count(*) from transcription_batches where status = 'done'"));
    }
}
