using Nytka.Audio.Frames;

namespace Nytka.Audio.Decoding;

/// <summary>
/// Decoded audio plus the capture time of every sample. Frames sit back to back in
/// <see cref="Samples"/>, but their capture times may jump: the pendant stops sending in long
/// silence and Bluetooth drops frames. Anything that needs a time asks this class, never
/// divides a sample index by the sample rate.
/// </summary>
public sealed class Timeline
{
    public const int SampleRate = 16000;

    private const int SamplesPerMs = SampleRate / 1000;

    private readonly long[] _frameStarts;

    private Timeline(CodecInfo codec, IReadOnlyList<Frame> frames, long[] frameStarts, short[] samples)
    {
        Codec = codec;
        Frames = frames;
        _frameStarts = frameStarts;
        Samples = samples;
    }

    /// <summary>The codec every frame of this timeline carries; its frame length is the grid the times and samples sit on.</summary>
    public CodecInfo Codec { get; }

    /// <summary>Duration of one frame: 20 ms for Opus, 10 ms for LC3.</summary>
    public int FrameMs => Codec.FrameMs;

    public int SamplesPerFrame => Codec.SamplesPerFrame;

    public IReadOnlyList<Frame> Frames { get; }

    public short[] Samples { get; }

    public long StartMs => _frameStarts.Length == 0 ? 0 : _frameStarts[0];

    public long EndMs => _frameStarts.Length == 0 ? 0 : _frameStarts[^1] + FrameMs;

    /// <summary>
    /// Decodes the frames in order with the decoder of their codec (<see cref="Codecs"/>). A frame captured before the
    /// previous one ended (the phone's clock stepped back) moves to the end of the previous frame, so times never go
    /// backwards. All frames carry one codec: a capture session holds one, and so does a timeline.
    /// </summary>
    public static Timeline Decode(IReadOnlyList<Frame> frames)
    {
        var codec = frames.Count == 0 ? Codecs.Opus : Codecs.Get(frames[0].Codec);
        if (frames.Any(f => f.Codec != codec.Value))
        {
            throw new ArgumentException("A timeline holds frames of one codec.", nameof(frames));
        }

        using var decoder = codec.Decoder!();
        var samplesPerFrame = codec.SamplesPerFrame;
        var starts = new long[frames.Count];
        var samples = new short[frames.Count * samplesPerFrame];
        for (var i = 0; i < frames.Count; i++)
        {
            var start = frames[i].CapturedAtMs;
            if (i > 0 && start < starts[i - 1] + codec.FrameMs)
            {
                start = starts[i - 1] + codec.FrameMs;
            }

            starts[i] = start;
            decoder.Decode(frames[i].Payload.Span).CopyTo(samples, i * samplesPerFrame);
        }

        return new Timeline(codec, frames, starts, samples);
    }

    /// <summary>
    /// PCM recorded without a break, such as a WAV file, which carries no capture times: frame i starts 20·i ms
    /// after 0 (the grid of <see cref="Codecs.Opus"/>). A partial last frame is dropped.
    /// </summary>
    public static Timeline Continuous(short[] samples)
    {
        var codec = Codecs.Opus;
        var perFrame = codec.SamplesPerFrame;
        var count = samples.Length / perFrame;
        var frames = new Frame[count];
        var starts = new long[count];
        for (var i = 0; i < count; i++)
        {
            starts[i] = (long)i * codec.FrameMs;
            frames[i] = new Frame((uint)i, starts[i], ReadOnlyMemory<byte>.Empty);
        }

        return new Timeline(codec, frames, starts, samples[..(count * perFrame)]);
    }

    public long CaptureMsAt(int sampleIndex) =>
        _frameStarts[sampleIndex / SamplesPerFrame] + sampleIndex % SamplesPerFrame / SamplesPerMs;

    /// <summary>The first sample captured at or after <paramref name="captureMs"/>.</summary>
    public int SampleIndexAt(long captureMs)
    {
        if (_frameStarts.Length == 0)
        {
            return 0;
        }

        var frame = Array.BinarySearch(_frameStarts, captureMs);
        if (frame < 0)
        {
            frame = ~frame - 1;
        }

        if (frame < 0)
        {
            return 0;
        }

        var within = captureMs - _frameStarts[frame];
        if (within >= FrameMs)
        {
            return Math.Min((frame + 1) * SamplesPerFrame, Samples.Length);
        }

        return frame * SamplesPerFrame + (int)(within * SamplesPerMs);
    }
}
