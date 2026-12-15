using Nytka.Audio.Frames;

namespace Nytka.Audio.Decoding;

/// <summary>
/// Playback and card clips are Ogg Opus. A codec other than Opus is decoded to PCM and encoded again as Opus FS320
/// frames, so the stream, its index and its range requests keep one format whatever recorder made the audio. (WAV was
/// the other choice: it is 8 times larger than Opus at 32 kbit/s, and every client would learn a second type.)
/// </summary>
public static class OpusTranscoder
{
    /// <summary>
    /// The frames as Opus frames of 20 ms. Opus frames pass through untouched, as the same packets. Other codecs are
    /// decoded and encoded again: each run of frames that follow each other in capture time becomes whole 20 ms
    /// frames (the last one padded with silence), starting at the run's first capture time.
    /// </summary>
    public static IReadOnlyList<Frame> ToOpusFrames(IReadOnlyList<Frame> frames)
    {
        if (frames.Count == 0 || frames[0].Codec == ChunkFormat.OpusFs320)
        {
            return frames;
        }

        var timeline = Timeline.Decode(frames);
        var encoder = new OpusFrameEncoder();
        var perOpus = Codecs.Opus.SamplesPerFrame;
        var perFrame = timeline.SamplesPerFrame;
        var result = new List<Frame>();
        var runStart = 0;
        for (var i = 1; i <= frames.Count; i++)
        {
            if (i < frames.Count && timeline.CaptureMsAt(i * perFrame) == timeline.CaptureMsAt((i - 1) * perFrame) + timeline.FrameMs)
            {
                continue;
            }

            var run = timeline.Samples.AsSpan(runStart * perFrame, (i - runStart) * perFrame);
            for (var at = 0; at < run.Length; at += perOpus)
            {
                var block = new short[perOpus];
                run[at..Math.Min(run.Length, at + perOpus)].CopyTo(block);
                var captured = timeline.CaptureMsAt(runStart * perFrame + at);
                result.Add(new Frame((uint)result.Count, captured, encoder.Encode(block)));
            }

            runStart = i;
        }

        return result;
    }
}
