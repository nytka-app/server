using System.Security.Cryptography;
using Microsoft.Net.Http.Headers;
using Nytka.Audio.Decoding;
using Nytka.Audio.Frames;
using Nytka.Audio.Playback;
using Nytka.Server.Auth;
using Nytka.Storage;

namespace Nytka.Server.Api;

/// <summary>
/// Playback (docs/specs/v0.8.md): a conversation's speech audio as one Ogg Opus stream, and the map from stream
/// positions to capture times. Both need <c>read</c>. The stream is built from the stored Opus packets and is
/// identical every time, so range requests and <c>If-Range</c> work; <see cref="PlaybackCache"/> keeps the
/// last one so a player's burst of range requests builds it once.
/// </summary>
public static class AudioEndpoints
{
    public const string OggMediaType = "audio/ogg";

    /// <summary>The largest Opus packet; the chunk format allows more, and a longer frame is not audio.</summary>
    public const int MaxOpusPacketBytes = 1275;

    public static RouteGroupBuilder MapAudio(this RouteGroupBuilder api)
    {
        var audio = api.MapGroup("/conversations/{id:guid}/audio");
        audio.MapGet("", StreamAsync).AllowRead();
        audio.MapGet("/index", IndexAsync).AllowRead();
        return api;
    }

    public sealed record IndexRun(int OffsetMs, DateTime StartedAt, DateTime EndedAt);

    public sealed record AudioIndex(int DurationMs, IReadOnlyList<IndexRun> Runs);

    private static async Task<IResult> StreamAsync(Guid id, BatchStore batches, PlaybackCache cache, CancellationToken ct)
    {
        var version = await batches.SpeechAudioVersionAsync(id, ct);
        if (version.Count == 0)
        {
            return NotFound();
        }

        var stream = await cache.GetAsync(id, version, async token =>
        {
            var frames = await FramesAsync(id, batches, token);
            if (frames.Count == 0)
            {
                return null;
            }

            var body = OggOpusWriter.Write([.. frames.Select(f => f.Payload)], Serial(id));
            return new PlaybackStream(body, Convert.ToHexString(SHA256.HashData(body).AsSpan(0, 16)));
        }, ct);

        return stream is null
            ? NotFound()
            : Results.File(stream.Body, OggMediaType, entityTag: new EntityTagHeaderValue($"\"{stream.Tag}\""), enableRangeProcessing: true);
    }

    private static async Task<IResult> IndexAsync(Guid id, BatchStore batches, CancellationToken ct)
    {
        var frames = await FramesAsync(id, batches, ct);
        if (frames.Count == 0)
        {
            return NotFound();
        }

        var map = PlaybackMap.Build(frames);
        return Results.Ok(new AudioIndex(
            map.DurationMs,
            [.. map.Runs.Select(r => new IndexRun(
                r.OffsetMs, DateTimeOffset.FromUnixTimeMilliseconds(r.StartMs).UtcDateTime, DateTimeOffset.FromUnixTimeMilliseconds(r.EndMs).UtcDateTime))]));
    }

    /// <summary>The frames of every stored piece, in order. A piece that does not parse and a frame over the Opus maximum are skipped, never reported.</summary>
    private static async Task<IReadOnlyList<Frame>> FramesAsync(Guid id, BatchStore batches, CancellationToken ct) =>
        ReadOpusFrames(await batches.SpeechAudioBodiesAsync(id, ct));

    /// <summary>
    /// The frames as Opus, what the Ogg stream and its index hold: another codec is decoded and encoded again
    /// (<see cref="OpusTranscoder"/>), so playback and card clips look the same whatever recorder made the audio.
    /// </summary>
    public static IReadOnlyList<Frame> ReadOpusFrames(IEnumerable<byte[]> bodies) => OpusTranscoder.ToOpusFrames(ReadFrames(bodies));

    /// <summary>The frames of stored pieces in order, in their own codec, skipping what <see cref="FramesAsync"/> skips.</summary>
    public static List<Frame> ReadFrames(IEnumerable<byte[]> bodies)
    {
        var frames = new List<Frame>();
        foreach (var body in bodies)
        {
            try
            {
                frames.AddRange(ChunkFormat.Read(body).Frames.Where(f => f.Codec != ChunkFormat.OpusFs320 || f.Payload.Length <= MaxOpusPacketBytes));
            }
            catch (ChunkFormatException)
            {
            }
        }

        return frames;
    }

    /// <summary>A stable stream serial from the conversation id.</summary>
    private static uint Serial(Guid id) => BitConverter.ToUInt32(id.ToByteArray(), 12);

    private static IResult NotFound() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No audio for this conversation.");
}
