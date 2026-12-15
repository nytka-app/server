namespace Nytka.Audio.Decoding;

/// <summary>Decodes the frames of one stream, in order, to 16 kHz mono PCM.</summary>
public interface IFrameDecoder : IDisposable
{
    /// <summary>
    /// Always returns one frame of samples. A frame the decoder rejects becomes silence, so the stream keeps its length
    /// and its capture times.
    /// </summary>
    short[] Decode(ReadOnlySpan<byte> frame);
}
