namespace Nytka.Audio.Frames;

/// <summary>
/// One frame of a recorder's codec and the phone's wall-clock time when it arrived. <paramref name="Codec"/> is the
/// chunk's codec byte, which sets the frame's duration (20 ms for Opus, 10 ms for LC3).
/// </summary>
public readonly record struct Frame(uint Seq, long CapturedAtMs, ReadOnlyMemory<byte> Payload, byte Codec = ChunkFormat.OpusFs320)
{
    public int DurationMs => Codecs.Find(Codec)?.FrameMs ?? throw new NotSupportedException($"Codec {Codec} has no frame length.");

    public long EndMs => CapturedAtMs + DurationMs;
}
