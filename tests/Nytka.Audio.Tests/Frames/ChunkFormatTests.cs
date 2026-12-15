using Nytka.Audio.Decoding;
using Nytka.Audio.Tests.Decoding;
using Nytka.Audio.Frames;

namespace Nytka.Audio.Tests.Frames;

public class ChunkFormatTests
{
    // The Android plan's ChunkWriterTest uses the same bytes. Change both or neither.
    private const string GoldenHex =
        "4e59544b011500112233445566778899aabbccddeeff0700000000d78792990100000200000000000000030001020314000000"
        + "02000405";

    private static readonly Chunk Golden = new(
        Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"),
        ChunkFormat.OpusFs320,
        FirstSeq: 7,
        BaseTimeMs: 1_759_100_000_000,
        Frames:
        [
            new Frame(7, 1_759_100_000_000, new byte[] { 1, 2, 3 }),
            new Frame(8, 1_759_100_000_020, new byte[] { 4, 5 }),
        ]);

    private static byte[] GoldenBytes() => Convert.FromHexString(GoldenHex);

    [Fact]
    public void Reads_the_golden_chunk()
    {
        var chunk = ChunkFormat.Read(GoldenBytes());

        Assert.Equal(Golden.Session, chunk.Session);
        Assert.Equal(7u, chunk.FirstSeq);
        Assert.Equal(8u, chunk.LastSeq);
        Assert.Equal(1_759_100_000_000, chunk.BaseTimeMs);
        Assert.Equal(2, chunk.Frames.Count);
        Assert.Equal(8u, chunk.Frames[1].Seq);
        Assert.Equal(1_759_100_000_020, chunk.Frames[1].CapturedAtMs);
        Assert.Equal(new byte[] { 4, 5 }, chunk.Frames[1].Payload.ToArray());
    }

    [Fact]
    public void Writes_the_golden_chunk() =>
        Assert.Equal(GoldenHex, Convert.ToHexString(ChunkFormat.Write(Golden)).ToLowerInvariant());

    [Fact]
    public void Round_trips() =>
        Assert.Equal(GoldenBytes(), ChunkFormat.Write(ChunkFormat.Read(GoldenBytes())));

    [Theory]
    [InlineData(3, 0x4C, "NYTK")]      // magic
    [InlineData(4, 0x02, "version")]   // version
    [InlineData(5, 0x14, "Codec 20")]  // unknown codec
    [InlineData(5, 50, "Codec 50")]    // AAC, reserved
    public void Rejects_a_bad_header(int index, byte value, string message)
    {
        var bytes = GoldenBytes();
        bytes[index] = value;

        var error = Assert.Throws<ChunkFormatException>(() => ChunkFormat.Read(bytes));
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Aac_stays_reserved() => Assert.Contains("Codec 50", Assert.Throws<ChunkFormatException>(
        () => ChunkFormat.Read(WithCodec(50))).Message, StringComparison.Ordinal);

    [Fact]
    public void Accepts_opus_always_and_lc3_when_the_library_loads()
    {
        var expected = Lc3FrameDecoder.IsLibraryAvailable() ? new[] { 21, 40 } : new[] { 21 };

        Assert.Equal(expected, ChunkFormat.AcceptedCodecs.ToArray());
    }

    [Fact]
    public void Refuses_lc3_while_the_library_is_missing()
    {
        if (Lc3FrameDecoder.IsLibraryAvailable())
        {
            return;
        }

        Assert.Contains("Codec 40", Assert.Throws<ChunkFormatException>(
            () => ChunkFormat.Read(WithCodec(40))).Message, StringComparison.Ordinal);
    }

    [Lc3Fact]
    public void Reads_an_lc3_chunk_with_10_ms_frames()
    {
        var chunk = ChunkFormat.Read(WithCodec(40));

        Assert.Equal(Codecs.Lc3.Value, chunk.Codec);
        Assert.All(chunk.Frames, f => Assert.Equal(10, f.DurationMs));
        Assert.Equal(ChunkFormat.Write(chunk), WithCodec(40));
    }

    private static byte[] WithCodec(byte codec)
    {
        var bytes = GoldenBytes();
        bytes[5] = codec;
        return bytes;
    }

    [Fact]
    public void Reads_a_stored_v1_chunk_unchanged()
    {
        var chunk = ChunkFormat.Read(GoldenBytes());

        Assert.Equal(ChunkFormat.OpusFs320, chunk.Codec);
        Assert.Equal(1, ChunkFormat.Version);
        Assert.Equal(GoldenBytes(), ChunkFormat.Write(chunk));
    }

    [Fact]
    public void Rejects_a_truncated_chunk() =>
        Assert.Contains("truncated", Assert.Throws<ChunkFormatException>(
            () => ChunkFormat.Read(GoldenBytes()[..^1])).Message, StringComparison.Ordinal);

    [Fact]
    public void Rejects_trailing_bytes() =>
        Assert.Contains("trailing", Assert.Throws<ChunkFormatException>(
            () => ChunkFormat.Read([.. GoldenBytes(), 0])).Message, StringComparison.Ordinal);

    [Fact]
    public void Rejects_a_chunk_without_frames()
    {
        var bytes = GoldenBytes()[..ChunkFormat.HeaderSize];
        bytes[34] = 0;

        Assert.Contains("no frames", Assert.Throws<ChunkFormatException>(
            () => ChunkFormat.Read(bytes)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_more_than_1500_frames()
    {
        var bytes = GoldenBytes();
        BitConverter.TryWriteBytes(bytes.AsSpan(34, 4), 1501u);

        Assert.Contains("1500", Assert.Throws<ChunkFormatException>(
            () => ChunkFormat.Read(bytes)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_a_chunk_above_512_KiB()
    {
        var bytes = new byte[ChunkFormat.MaxBytes + 1];
        GoldenBytes().CopyTo(bytes, 0);

        Assert.Contains("limit", Assert.Throws<ChunkFormatException>(
            () => ChunkFormat.Read(bytes)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Refuses_to_write_frames_out_of_sequence()
    {
        var broken = Golden with { Frames = [Golden.Frames[0], Golden.Frames[1] with { Seq = 9 }] };

        Assert.Throws<ArgumentException>(() => ChunkFormat.Write(broken));
    }

    [Fact]
    public void Refuses_to_write_a_frame_captured_before_the_base_time()
    {
        var broken = Golden with { BaseTimeMs = Golden.BaseTimeMs + 1 };

        Assert.Throws<ArgumentException>(() => ChunkFormat.Write(broken));
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(ChunkFormat.MaxBaseTimeMs + 1)]
    public void Refuses_to_write_a_base_time_outside_the_supported_range(long baseTimeMs)
    {
        var broken = Golden with { BaseTimeMs = baseTimeMs };

        Assert.Contains("supported range", Assert.Throws<ArgumentException>(
            () => ChunkFormat.Write(broken)).Message, StringComparison.Ordinal);
    }
}
