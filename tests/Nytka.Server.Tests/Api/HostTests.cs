using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Nytka.Audio.Decoding;
using Nytka.Audio.Voice;

namespace Nytka.Server.Tests.Api;

public class HostTests(PostgresFixture db) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Healthz_needs_no_token()
    {
        using var factory = new NytkaApiFactory(db);

        var response = await factory.CreateClient().GetAsync("/healthz");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Api_refuses_a_missing_token()
    {
        using var factory = new NytkaApiFactory(db);

        var response = await factory.CreateClient().GetAsync("/api/v1/info");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Api_refuses_a_wrong_token()
    {
        using var factory = new NytkaApiFactory(db);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", NytkaApiFactory.Token + "x");

        var response = await client.GetAsync("/api/v1/info");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Info_reports_api_version_1()
    {
        using var factory = new NytkaApiFactory(db);

        var info = await factory.CreateAuthorizedClient().GetFromJsonAsync<JsonElement>("/api/v1/info");

        Assert.Equal(1, info.GetProperty("apiVersion").GetInt32());
        Assert.False(string.IsNullOrEmpty(info.GetProperty("serverVersion").GetString()));
        Assert.Equal("admin", info.GetProperty("scope").GetString());
        Assert.Equal(Lc3FrameDecoder.IsLibraryAvailable() ? [21, 40] : [21], info.GetProperty("codecs").EnumerateArray().Select(c => c.GetInt32()));
        // The build copies the speaker model beside the binaries when scripts/fetch-speaker-model.sh fetched it.
        Assert.Equal(
            File.Exists(SpeakerEmbedder.DefaultPath) ? ["offline-sync", "voice", "people", "review", "briefs", "tags", "tag-suggestions", "roles", "speech-kind", "context-ranges", "context-device", "context-activity", "context-now-playing", "context-gain", "task-kinds", "waiting-on", "task-create", "ledger", "calendar-feed", "auto-names", "review-clips", "usage", "transcript-upgrade", "summary-templates", "quality", "phone-segments", "labeling", "topics", "rollups", "related", "today", "events", "insights", "nudges"] : ["offline-sync", "people", "review", "briefs", "tags", "tag-suggestions", "roles", "speech-kind", "context-ranges", "context-device", "context-activity", "context-now-playing", "context-gain", "task-kinds", "waiting-on", "task-create", "ledger", "calendar-feed", "auto-names", "review-clips", "usage", "transcript-upgrade", "summary-templates", "quality", "phone-segments", "labeling", "topics", "rollups", "related", "today", "events", "insights", "nudges"],
            info.GetProperty("features").EnumerateArray().Select(f => f.GetString()));
    }

    [Fact]
    public async Task Info_lists_review_and_briefs_with_no_calendar_feed()
    {
        using var factory = new NytkaApiFactory(db);

        var info = await factory.CreateAuthorizedClient().GetFromJsonAsync<JsonElement>("/api/v1/info");

        var features = info.GetProperty("features").EnumerateArray().Select(f => f.GetString()).ToList();
        Assert.Contains("review", features);
        Assert.Contains("briefs", features);
    }

    [Theory]
    [InlineData("Nytka:AdminToken", null, "Nytka__AdminToken")]
    [InlineData("Nytka:AdminToken", "too-short", "Nytka__AdminToken")]
    [InlineData("Nytka:Stt:Url", null, "Nytka__Stt__Url")]
    [InlineData("Nytka:Stt:Url", "not a url", "Nytka__Stt__Url")]
    [InlineData("Nytka:Memories:Enabled", "maybe", "Nytka__Memories__Enabled")]
    [InlineData("Nytka:Search:Dictionary", "klingon", "Nytka__Search__Dictionary")]
    public void Refuses_to_start_with_bad_settings(string key, string? value, string message)
    {
        using var factory = new NytkaApiFactory(db, settings =>
        {
            if (value is null)
            {
                settings.Remove(key);
            }
            else
            {
                settings[key] = value;
            }
        });

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains(message, error.ToString(), StringComparison.Ordinal);
    }
}
