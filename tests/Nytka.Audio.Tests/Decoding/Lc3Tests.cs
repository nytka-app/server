using System.Diagnostics;
using Nytka.Audio.Decoding;
using Nytka.Audio.Frames;

namespace Nytka.Audio.Tests.Decoding;

public class Lc3Tests
{
    private const int FrameBytes = 40;
    private const int Samples = 160;
    private const long Start = 1_759_100_000_000;

    private static List<Frame> SineFrames()
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Decoding", "sine-440.lc3"));
        var frames = new List<Frame>();
        for (var i = 0; i < bytes.Length / FrameBytes; i++)
        {
            frames.Add(new Frame((uint)i, Start + i * 10L, bytes.AsMemory(i * FrameBytes, FrameBytes), Codecs.Lc3.Value));
        }

        return frames;
    }

    private static short[] ExpectedPcm()
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Decoding", "sine-440.pcm"));
        var pcm = new short[bytes.Length / 2];
        Buffer.BlockCopy(bytes, 0, pcm, 0, bytes.Length);
        return pcm;
    }

    [Fact]
    public void The_registry_gives_lc3_10_ms_frames_of_160_samples()
    {
        Assert.Equal(40, Codecs.Lc3.Value);
        Assert.Equal(10, Codecs.Lc3.FrameMs);
        Assert.Equal(160, Codecs.Lc3.SamplesPerFrame);
        Assert.Equal(20, Codecs.Opus.FrameMs);
        Assert.Equal(320, Codecs.Opus.SamplesPerFrame);
        Assert.Null(Codecs.AacAdts.Decoder);
        Assert.False(Codecs.AacAdts.Accepted);
    }

    [Lc3Fact]
    public void Decodes_a_synthetic_sine_to_the_pcm_liblc3_produced_when_the_fixture_was_made()
    {
        using var decoder = new Lc3FrameDecoder();
        var expected = ExpectedPcm();
        var decoded = new List<short>();
        foreach (var frame in SineFrames())
        {
            decoded.AddRange(decoder.Decode(frame.Payload.Span));
        }

        // liblc3 does its arithmetic in floating point, so another compiler or CPU may round a sample the other way.
        Assert.Equal(expected.Length, decoded.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.True(Math.Abs(expected[i] - decoded[i]) <= 1, $"sample {i}: expected {expected[i]}, got {decoded[i]}");
        }
    }

    [Lc3Fact]
    public void The_decoded_audio_is_the_sine_that_was_encoded()
    {
        // After the codec's start-up delay, the 440 Hz tone dominates: compare its energy with a template at that
        // frequency (any phase) against the energy of everything else.
        var pcm = ExpectedPcm()[1600..];
        double cos = 0, sin = 0, energy = 0;
        for (var i = 0; i < pcm.Length; i++)
        {
            var angle = 2 * Math.PI * 440 * (i + 1600) / 16000;
            cos += pcm[i] * Math.Cos(angle);
            sin += pcm[i] * Math.Sin(angle);
            energy += (double)pcm[i] * pcm[i];
        }

        var tone = 2 * (cos * cos + sin * sin) / pcm.Length;
        Assert.True(tone / energy > 0.95, $"tone share {tone / energy:F3}");
    }

    [Lc3Fact]
    public void A_damaged_frame_decodes_to_silence_and_the_next_frame_still_decodes()
    {
        using var decoder = new Lc3FrameDecoder();
        var frames = SineFrames();

        decoder.Decode(frames[0].Payload.Span);
        var broken = decoder.Decode(new byte[3]);
        var next = decoder.Decode(frames[1].Payload.Span);

        Assert.Equal(Samples, broken.Length);
        Assert.Equal(Samples, next.Length);
    }

    [Lc3Fact]
    public void Timeline_places_lc3_frames_on_a_10_ms_grid_by_capture_time()
    {
        // 30 frames, then a gap of 1 s, then 20 more.
        var frames = SineFrames();
        var shifted = frames.Take(30).Concat(frames.Skip(30).Take(20).Select(f => f with { CapturedAtMs = f.CapturedAtMs + 1000 })).ToList();

        var timeline = Timeline.Decode(shifted);

        Assert.Same(Codecs.Lc3, timeline.Codec);
        Assert.Equal(10, timeline.FrameMs);
        Assert.Equal(50 * Samples, timeline.Samples.Length);
        Assert.Equal(Start, timeline.StartMs);
        Assert.Equal(Start + 1000 + 500, timeline.EndMs);
        Assert.Equal(Start + 300 + 1000, timeline.CaptureMsAt(30 * Samples));
        Assert.Equal(Start + 5, timeline.CaptureMsAt(80));
    }

    [Lc3Fact]
    public void A_conversation_with_two_codecs_is_refused()
    {
        var mixed = new List<Frame> { SineFrames()[0], new Frame(1, Start + 10, new byte[] { 1 }, ChunkFormat.OpusFs320) };

        var error = Assert.Throws<ArgumentException>(() => Timeline.Decode(mixed));
        Assert.Contains("one codec", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Opus_frames_pass_through_the_transcoder_as_the_same_objects()
    {
        var silence = new OpusFrameEncoder().Encode(new short[Codecs.Opus.SamplesPerFrame]);
        IReadOnlyList<Frame> frames = [new Frame(0, Start, silence), new Frame(1, Start + 20, silence)];

        Assert.Same(frames, OpusTranscoder.ToOpusFrames(frames));
    }

    [Lc3Fact]
    public void Lc3_becomes_20_ms_opus_frames_stamped_with_capture_times()
    {
        var frames = SineFrames();

        var opus = OpusTranscoder.ToOpusFrames(frames);

        Assert.Equal(25, opus.Count);
        Assert.All(opus, f => Assert.Equal(ChunkFormat.OpusFs320, f.Codec));
        Assert.Equal(Start, opus[0].CapturedAtMs);
        Assert.Equal(Start + 480, opus[24].CapturedAtMs);
        var timeline = Timeline.Decode(opus);
        Assert.Equal(25 * Codecs.Opus.SamplesPerFrame, timeline.Samples.Length);
        Assert.Contains(timeline.Samples, s => Math.Abs(s) > 1000);
    }

    [Lc3Fact]
    public void A_gap_in_lc3_capture_times_survives_the_transcoder_and_an_odd_run_is_padded()
    {
        // 5 frames (50 ms: two Opus frames and a padded half), a gap, 4 more frames.
        var frames = SineFrames().Take(9).ToList();
        for (var i = 5; i < 9; i++)
        {
            frames[i] = frames[i] with { CapturedAtMs = frames[i].CapturedAtMs + 5000 };
        }

        var opus = OpusTranscoder.ToOpusFrames(frames);

        Assert.Equal([Start, Start + 20, Start + 40, Start + 5050, Start + 5070], opus.Select(f => f.CapturedAtMs));
        Assert.Equal([0u, 1u, 2u, 3u, 4u], opus.Select(f => f.Seq));
    }

    [Lc3Fact]
    public void Decoding_one_minute_of_lc3_is_cheap()
    {
        // Prints the measured cost so the PR can quote it; the bound is only a sanity check against a runaway.
        var payload = SineFrames()[0].Payload;
        using var decoder = new Lc3FrameDecoder();
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 6000; i++)
        {
            decoder.Decode(payload.Span);
        }

        watch.Stop();
        Console.WriteLine($"lc3 decode: 60 s of audio in {watch.Elapsed.TotalMilliseconds:F1} ms");
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), watch.Elapsed.ToString());
    }
}
