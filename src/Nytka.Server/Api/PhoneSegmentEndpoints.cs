using System.Text.Json;
using Microsoft.Extensions.Options;
using Nytka.Server.Ai;
using Nytka.Server.Jobs;
using Nytka.Server.Pipeline;
using Nytka.Storage;

namespace Nytka.Server.Api;

/// <summary>
/// Text the phone transcribed (docs/specs/phone-recorder.md): <c>POST /api/v1/segments</c>, with the <c>admin</c> scope
/// like chunk upload. No audio arrives here, and a segment's text goes nowhere but the database.
/// </summary>
public static class PhoneSegmentEndpoints
{
    public const int MaxBodyBytes = 512 * 1024;
    public const int MaxItems = 200;
    public const int MaxTextLength = 2000;
    public const string EnginePrefix = "phone:";
    public const int MaxEngineLength = 64;

    /// <summary>A segment may end this long after the request arrives: the phone's clock may run ahead a little.</summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(1);

    public static RouteGroupBuilder MapPhoneSegments(this RouteGroupBuilder api)
    {
        api.MapPost("/segments", UploadAsync);
        return api;
    }

    public sealed record UploadResponse(int Accepted, int Skipped);

    private static async Task<IResult> UploadAsync(
        HttpRequest request, PhoneSegmentStore store, ConversationStore conversations, JobQueue jobs, ILlmClient llm, IOptions<NytkaOptions> options, TimeProvider time,
        CancellationToken ct)
    {
        if (request.ContentLength > MaxBodyBytes)
        {
            return TooLarge();
        }

        var body = await ChunkEndpoints.ReadLimitedAsync(request.Body, MaxBodyBytes, ct);
        if (body is null)
        {
            return TooLarge();
        }

        var now = time.GetUtcNow();
        var parsed = Parse(body, now);
        if (parsed.Errors is { Count: > 0 } errors)
        {
            return Results.ValidationProblem(errors);
        }

        var (sessionId, items) = (parsed.SessionId, parsed.Items);
        var result = await store.StoreAsync(
            sessionId, items, options.Value.Conversations.Gap, now,
            async (connection, transaction, conversationId, token) =>
            {
                // The merged conversation reads differently: summarize it again, and never show pending without a job.
                if (!llm.IsConfigured)
                {
                    return;
                }
                await conversations.MarkEnrichmentPendingAsync(connection, transaction, conversationId, resetFailures: true, token);
                await jobs.EnqueueAsync(
                    connection, transaction, JobKinds.EnrichConversation, new EnrichPayload(conversationId, false),
                    JobKinds.EnrichConversationKey(conversationId), now, token);
            },
            ct);

        if (result.ConflictIndex is { } index)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"items[{index}].id is held with other times or other text.");
        }

        var response = new UploadResponse(result.Accepted, result.Skipped);
        return result.Accepted > 0 ? Results.Accepted(value: response) : Results.Ok(response);
    }

    private static IResult TooLarge() => Results.Problem(
        statusCode: StatusCodes.Status413PayloadTooLarge, title: $"A request may not exceed {MaxBodyBytes} bytes.");

    internal sealed record Parsed(Guid SessionId, IReadOnlyList<PhoneSegment> Items, Dictionary<string, string[]>? Errors);

    /// <summary>Reads and checks a body. An error names the field (<c>items[3].text</c>) and never repeats its value.</summary>
    internal static Parsed Parse(byte[] body, DateTimeOffset now)
    {
        var errors = new Dictionary<string, string[]>();
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            errors["body"] = ["Must be a JSON object."];
            return new Parsed(Guid.Empty, [], errors);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                errors["body"] = ["Must be a JSON object."];
                return new Parsed(Guid.Empty, [], errors);
            }

            var sessionId = Guid.Empty;
            if (!root.TryGetProperty("sessionId", out var session) || !TryGuid(session, out sessionId))
            {
                errors["sessionId"] = ["Must be a UUID."];
            }

            var items = new List<PhoneSegment>();
            if (!root.TryGetProperty("items", out var array) || array.ValueKind != JsonValueKind.Array)
            {
                errors["items"] = ["Must be an array."];
            }
            else if (array.GetArrayLength() is 0 or > MaxItems)
            {
                errors["items"] = [$"Must hold 1 to {MaxItems} items."];
            }
            else
            {
                var index = 0;
                foreach (var element in array.EnumerateArray())
                {
                    Item(element, $"items[{index++}]", now, errors, items);
                }
            }

            return new Parsed(sessionId, items, errors);
        }
    }

    private static void Item(JsonElement element, string path, DateTimeOffset now, Dictionary<string, string[]> errors, List<PhoneSegment> items)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            errors[path] = ["Must be an object."];
            return;
        }

        var before = errors.Count;
        var id = Guid.Empty;
        if (!element.TryGetProperty("id", out var idElement) || !TryGuid(idElement, out id))
        {
            errors[$"{path}.id"] = ["Must be a UUID."];
        }

        var startedAt = Time(element, "startedAt", path, errors);
        var endedAt = Time(element, "endedAt", path, errors);
        if (startedAt is { } start && endedAt is { } end)
        {
            if (start >= end)
            {
                errors[$"{path}.endedAt"] = ["Must be later than startedAt."];
            }
            else if (end > now + ClockSkew)
            {
                errors[$"{path}.endedAt"] = ["Must be no later than the request time plus one minute."];
            }
        }

        var text = string.Empty;
        if (!element.TryGetProperty("text", out var textElement) || textElement.ValueKind != JsonValueKind.String
            || (text = textElement.GetString()!.Trim()).Length is 0 or > MaxTextLength)
        {
            errors[$"{path}.text"] = [$"Must be a string of 1 to {MaxTextLength} characters."];
        }

        var engine = string.Empty;
        if (!element.TryGetProperty("engine", out var engineElement) || engineElement.ValueKind != JsonValueKind.String
            || !(engine = engineElement.GetString()!).StartsWith(EnginePrefix, StringComparison.Ordinal)
            || engine.Length == EnginePrefix.Length || engine.Length > MaxEngineLength || engine.Any(char.IsControl))
        {
            errors[$"{path}.engine"] = [$"Must start with {EnginePrefix} and name the engine."];
        }

        string? language = null;
        if (element.TryGetProperty("language", out var languageElement) && languageElement.ValueKind != JsonValueKind.Null)
        {
            if (languageElement.ValueKind != JsonValueKind.String || !IsLanguageCode(language = languageElement.GetString()!))
            {
                errors[$"{path}.language"] = ["Must be an ISO 639-1 code such as uk, or left out."];
            }
        }

        if (errors.Count == before)
        {
            items.Add(new PhoneSegment(id, startedAt!.Value, endedAt!.Value, text, engine, language));
        }
    }

    private static bool IsLanguageCode(string value) => value.Length == 2 && value.All(char.IsAsciiLetterLower);

    private static bool TryGuid(JsonElement element, out Guid id)
    {
        id = Guid.Empty;
        return element.ValueKind == JsonValueKind.String && Guid.TryParse(element.GetString(), out id) && id != Guid.Empty;
    }

    /// <summary>An ISO 8601 time with an offset, cut to whole microseconds as the database holds it.</summary>
    private static DateTimeOffset? Time(JsonElement element, string name, string path, Dictionary<string, string[]> errors)
    {
        if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            && value.TryGetDateTimeOffset(out var time))
        {
            return new DateTimeOffset(time.UtcTicks - (time.UtcTicks % 10), TimeSpan.Zero);
        }

        errors[$"{path}.{name}"] = ["Must be an ISO 8601 time with an offset."];
        return null;
    }
}
