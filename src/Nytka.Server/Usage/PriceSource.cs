using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Nytka.Server.Settings;
using Nytka.Storage;

namespace Nytka.Server.Usage;

/// <summary>What the shared table charges one engine for async transcription, in US dollars per million tokens.</summary>
public sealed record SourceRate(string Id, decimal AudioUsdPerMillionTokens, decimal TextInUsdPerMillionTokens, decimal TextOutUsdPerMillionTokens);

/// <summary>
/// The shared price table as the server last saw it: <paramref name="Engines"/> are its <c>engines</c> rows, <paramref name="FetchedAt"/>
/// when this body was fetched (null: there is none), <paramref name="Error"/> why the latest fetch failed (null: it did not, or none was tried).
/// </summary>
public sealed record SourceSnapshot(IReadOnlyList<(IReadOnlyList<string> Match, SourceRate? Rate)> Engines, DateTimeOffset? FetchedAt, string? Error)
{
    public static SourceSnapshot None { get; } = new([], null, null);

    /// <summary>The first row whose <c>match</c> fits <paramref name="engine"/> (case-insensitive regex searched in the name), or null when none does or its rates are incomplete.</summary>
    public SourceRate? Find(string engine)
    {
        foreach (var (match, rate) in Engines)
        {
            if (match.Any(pattern => Matches(pattern, engine)))
            {
                return rate;
            }
        }

        return null;
    }

    private static bool Matches(string pattern, string engine)
    {
        try
        {
            return Regex.IsMatch(engine, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
        }
        catch (Exception error) when (error is ArgumentException or RegexMatchTimeoutException)
        {
            return false;
        }
    }
}

/// <summary>
/// Reads the one shared price table (<c>GET prices.sourceUrl</c>, docs/specs/usage.md) when the operator sets it, and keeps the
/// last body it fetched with its time. A failed fetch falls back to that copy; with no copy there are no prices. The server holds
/// no price of its own. A key (<c>prices.apiKey</c>, environment only) goes as a bearer token; redirects are never followed.
/// </summary>
public sealed partial class PriceSource(IHttpClientFactory clients, SettingsService settings, PriceCopyStore copies, TimeProvider time, ILogger<PriceSource> logger)
{
    public const string UrlKey = "prices.sourceUrl";
    public const string KeyKey = "prices.apiKey";
    public const string ClientName = "prices";
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private volatile string? _lastError;

    /// <summary>Fetches the table now; on failure the last copy, with the failure in <see cref="SourceSnapshot.Error"/>. Nothing when no source is set.</summary>
    public async Task<SourceSnapshot> CurrentAsync(CancellationToken ct)
    {
        if (settings.Get(UrlKey) is not { } url)
        {
            return SourceSnapshot.None;
        }

        string error;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (settings.Get(KeyKey) is { } key)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
            }

            using var http = clients.CreateClient(ClientName);
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                if (Parse(body) is { } engines)
                {
                    var now = time.GetUtcNow();
                    await copies.SaveAsync(body, now, ct);
                    _lastError = null;
                    return new SourceSnapshot(engines, now, null);
                }

                error = "The answer is not a price table with engines.";
            }
            else
            {
                error = $"The price source answered {(int)response.StatusCode}.";
            }
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException && !ct.IsCancellationRequested)
        {
            error = "The price source could not be reached.";
        }

        _lastError = error;
        LogFailed(logger, error);
        return await copies.GetAsync(ct) is { } copy && Parse(copy.Body) is { } kept
            ? new SourceSnapshot(kept, copy.FetchedAt, error)
            : new SourceSnapshot([], null, error);
    }

    /// <summary>What the usage view shows about the source without fetching: whether one is set, when the copy is from and the latest failure.</summary>
    public async Task<UsagePrices> StatusAsync(CancellationToken ct) =>
        settings.Get(UrlKey) is null
            ? new UsagePrices("none", null, null)
            : new UsagePrices("table", (await copies.GetAsync(ct))?.FetchedAt, _lastError);

    /// <summary>The <c>engines</c> rows of a table body, or null when it is not a table. A row with incomplete async rates keeps its match and no rate.</summary>
    public static IReadOnlyList<(IReadOnlyList<string> Match, SourceRate? Rate)>? Parse(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("engines", out var engines) || engines.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var rows = new List<(IReadOnlyList<string>, SourceRate?)>();
            foreach (var engine in engines.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object))
            {
                var match = engine.TryGetProperty("match", out var m) && m.ValueKind == JsonValueKind.Array
                    ? m.EnumerateArray().Where(p => p.ValueKind == JsonValueKind.String).Select(p => p.GetString()!).ToList()
                    : [];
                rows.Add((match, Rate(engine)));
            }

            return rows;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static SourceRate? Rate(JsonElement engine) =>
        engine.TryGetProperty("stt_async", out var stt) && stt.ValueKind == JsonValueKind.Object
        && Number(stt, "audio_input_per_million") is { } audio && Number(stt, "text_input_per_million") is { } textIn
        && Number(stt, "text_output_per_million") is { } textOut
            ? new SourceRate(engine.TryGetProperty("id", out var id) ? id.ToString() : "", audio, textIn, textOut)
            : null;

    private static decimal? Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) && number >= 0
            ? number
            : null;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Price source failed: {Error} Prices come from the last copy, or are unknown.")]
    private static partial void LogFailed(ILogger logger, string error);
}

/// <summary>What the usage view says about prices: <paramref name="Source"/> is <c>table</c> when <c>prices.sourceUrl</c> is set, else <c>none</c>.</summary>
public sealed record UsagePrices(string Source, DateTimeOffset? FetchedAt, string? Error);
