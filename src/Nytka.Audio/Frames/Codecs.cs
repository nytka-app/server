using Nytka.Audio.Decoding;

namespace Nytka.Audio.Frames;

/// <summary>One row of the codec registry (docs/specs/multi-device.md): what a chunk's codec byte means.</summary>
/// <param name="Value">The byte in the chunk header. Nytka's own values; 21 equals Omi's BLE value for Opus by history.</param>
/// <param name="Name">Short name for logs and docs.</param>
/// <param name="FrameMs">Duration of one frame. Zero for a codec whose frames carry their own length (not decodable yet).</param>
/// <param name="Decoder">Makes a decoder for one stream, or null when the codec has no decoder in this build.</param>
/// <param name="IsAvailable">Whether the decoder can run here (the native library for LC3 is loaded); a codec that is not available is refused like an unknown one.</param>
public sealed record CodecInfo(byte Value, string Name, int FrameMs, Func<IFrameDecoder>? Decoder, Func<bool> IsAvailable)
{
    /// <summary>PCM samples one frame decodes to, at <see cref="Timeline.SampleRate"/>.</summary>
    public int SamplesPerFrame => FrameMs * (Timeline.SampleRate / 1000);

    /// <summary>Whether chunks with this codec are accepted: it has a decoder and that decoder can run.</summary>
    public bool Accepted => Decoder is not null && IsAvailable();
}

/// <summary>
/// The codec registry. Adding a codec is one row here plus a decoder; the wire layout stays version 1. A row whose
/// <see cref="CodecInfo.Accepted"/> is false is refused like any unknown value.
/// </summary>
public static class Codecs
{
    public static CodecInfo Opus { get; } = new(ChunkFormat.OpusFs320, "opus", 20, () => new OpusFrameDecoder(), () => true);

    public static CodecInfo Lc3 { get; } = new(ChunkFormat.Lc3, "lc3", 10, () => new Lc3FrameDecoder(), Lc3FrameDecoder.IsLibraryAvailable);

    /// <summary>Reserved: Bee, only if its audio stops being encrypted. No decoder, so never accepted.</summary>
    public static CodecInfo AacAdts { get; } = new(ChunkFormat.AacAdts, "aac-adts", 0, null, () => false);

    public static IReadOnlyList<CodecInfo> All { get; } = [Opus, Lc3, AacAdts];

    /// <summary>The values chunks may carry, as <c>/api/v1/info</c> lists them.</summary>
    public static IReadOnlyList<int> AcceptedValues => [.. All.Where(c => c.Accepted).Select(c => (int)c.Value)];

    /// <summary>The row for <paramref name="value"/>, or null when no row has it.</summary>
    public static CodecInfo? Find(byte value) => value switch
    {
        ChunkFormat.OpusFs320 => Opus,
        ChunkFormat.Lc3 => Lc3,
        ChunkFormat.AacAdts => AacAdts,
        _ => null,
    };

    /// <summary>The row for a codec a chunk was already accepted with.</summary>
    public static CodecInfo Get(byte value) =>
        Find(value) is { Accepted: true } codec ? codec : throw new NotSupportedException($"Codec {value} has no decoder here.");
}
