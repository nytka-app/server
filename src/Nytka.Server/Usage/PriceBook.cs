using System.Text.Json;
using Nytka.Server.Settings;
using Nytka.Storage;

namespace Nytka.Server.Usage;

/// <summary>
/// <c>stt.calibration</c>: what the operator's own usage measured, not prices. Audio is billed by the token, <see cref="AudioTokensPerHour"/>
/// of them per hour of speech; every request pays for <see cref="RequestTokens"/> of text in; the answer pays per text token out,
/// one per <see cref="TextCharsPerToken"/> characters. The default is fitted to one real bill (4,717 batches, 16 hours of mostly
/// Ukrainian speech and 811,000 characters of text, 27 September to 20 October 2026): the request term also carries a per-request
/// charge the bill hides. An operator with other audio edits it.
/// </summary>
public sealed record Calibration(decimal AudioTokensPerHour, decimal RequestTokens, decimal TextCharsPerToken)
{
    public const string Key = "stt.calibration";

    public const string Default = """{"audioTokensPerHour":30000,"requestTokens":390,"textCharsPerToken":3}""";

    public static string? Validate(string json) => TryParse(json, out _);

    /// <summary>The calibration, or the default when <paramref name="json"/> is not one (the validator keeps that from being saved).</summary>
    public static Calibration Parse(string? json) =>
        json is not null && TryParse(json, out var parsed) is null ? parsed : Parse(Default);

    private static string? TryParse(string json, out Calibration calibration)
    {
        calibration = new Calibration(0, 0, 1);
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || root.EnumerateObject().Any(p => p.Name is not ("audioTokensPerHour" or "requestTokens" or "textCharsPerToken")))
            {
                return "Must be an object of audioTokensPerHour, requestTokens and textCharsPerToken.";
            }

            if (Number(root, "audioTokensPerHour") is not { } audio || Number(root, "requestTokens") is not { } request
                || Number(root, "textCharsPerToken") is not { } chars || audio <= 0 || chars <= 0)
            {
                return "audioTokensPerHour and textCharsPerToken must be numbers above 0, requestTokens a number from 0 to 1000000.";
            }

            calibration = new Calibration(audio, request, chars);
            return null;
        }
        catch (JsonException)
        {
            return "Must be a JSON object.";
        }
    }

    private static decimal? Number(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) && number >= 0 && number <= 1_000_000
            ? number
            : null;
}

/// <summary>
/// What an engine costs, in order: the operator's own <c>stt.prices</c> row (their data, 0 where they say so), else the shared
/// table's <c>engines</c> row read by <see cref="PriceSource"/> with the operator's <see cref="Calibration"/>, else UNKNOWN (null).
/// An unknown cost is stored and shown as unknown, never as 0.
/// </summary>
public sealed class PriceBook(SettingsService settings, PriceSource source)
{
    /// <summary>The engine's rate, or null when no price names it. The shared table is only fetched when the operator's does not name the engine.</summary>
    public async Task<UsageRate?> RateOfAsync(string engine, CancellationToken ct)
    {
        if (UsageSettings.Prices(settings).RateOf(engine) is { } own)
        {
            return own;
        }

        if ((await source.CurrentAsync(ct)).Find(engine) is not { } row)
        {
            return null;
        }

        var calibration = UsageSettings.CalibrationOf(settings);
        return new EnginePrice(
            calibration.AudioTokensPerHour, row.AudioUsdPerMillionTokens, calibration.RequestTokens, row.TextInUsdPerMillionTokens,
            calibration.TextCharsPerToken, row.TextOutUsdPerMillionTokens).Rate;
    }
}
