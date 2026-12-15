using Concentus;

namespace Nytka.Audio.Decoding;

/// <summary>
/// Decodes Opus FS320 frames to 16 kHz mono PCM. Opus keeps state between frames, so use one
/// decoder per stream, in order.
/// </summary>
public sealed class OpusFrameDecoder : IFrameDecoder
{
    private const int SamplesPerFrame = 320;

    private readonly IOpusDecoder _decoder = OpusCodecFactory.CreateDecoder(Timeline.SampleRate, 1);

    /// <summary>
    /// Always returns 320 samples. A frame the decoder rejects becomes 20 ms of silence, so the
    /// stream keeps its length and its capture times.
    /// </summary>
    public short[] Decode(ReadOnlySpan<byte> frame)
    {
        var pcm = new short[SamplesPerFrame];
        try
        {
            var decoded = _decoder.Decode(frame, pcm, SamplesPerFrame);
            if (decoded != SamplesPerFrame)
            {
                Array.Clear(pcm);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            Array.Clear(pcm);
            _decoder.ResetState();
        }

        return pcm;
    }

    public void Dispose()
    {
    }
}
