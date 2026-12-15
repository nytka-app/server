using System.Runtime.InteropServices;
using Nytka.Audio.Frames;

namespace Nytka.Audio.Decoding;

/// <summary>
/// Decodes LC3 (Bluetooth LE Audio) frames of 10 ms at 16 kHz to PCM with liblc3 (Apache-2.0, built by
/// scripts/fetch-liblc3.sh; the image carries it). LC3 keeps state between frames, so use one decoder per stream, in
/// order. No managed LC3 decoder exists, so this binds the native library; without it
/// <see cref="IsLibraryAvailable"/> is false and the codec is refused like an unknown one.
/// </summary>
public sealed unsafe class Lc3FrameDecoder : IFrameDecoder
{
    private const int FrameUs = 10_000;
    private const int PcmFormatS16 = 0;
    private const string Library = "lc3";

    private static readonly Lazy<bool> Available = new(Probe);

    private static readonly string[] Names = ["liblc3.so", "liblc3.dylib"];

    private readonly void* _memory;
    private readonly nint _decoder;

    static Lc3FrameDecoder() => NativeLibrary.SetDllImportResolver(typeof(Lc3FrameDecoder).Assembly, Resolve);

    public Lc3FrameDecoder()
    {
        var size = decoder_size(FrameUs, Timeline.SampleRate);
        _memory = NativeMemory.AlignedAlloc(size, (nuint)sizeof(nint));
        _decoder = setup_decoder(FrameUs, Timeline.SampleRate, 0, (nint)_memory);
        if (_decoder == 0)
        {
            NativeMemory.AlignedFree(_memory);
            throw new InvalidOperationException("liblc3 refused the decoder parameters.");
        }
    }

    /// <summary>Whether liblc3 loads here and answers for a 10 ms, 16 kHz decoder.</summary>
    public static bool IsLibraryAvailable() => Available.Value;

    /// <summary>
    /// Always returns 160 samples. A frame the decoder rejects becomes 10 ms of silence, so the stream keeps its length
    /// and its capture times.
    /// </summary>
    public short[] Decode(ReadOnlySpan<byte> frame)
    {
        var pcm = new short[Codecs.Lc3.SamplesPerFrame];
        fixed (byte* input = frame)
        fixed (short* output = pcm)
        {
            if (decode(_decoder, input, frame.Length, PcmFormatS16, output, 1) < 0)
            {
                Array.Clear(pcm);
            }
        }

        return pcm;
    }

    public void Dispose() => NativeMemory.AlignedFree(_memory);

    /// <summary>Looks for the library in Native/ beside the binaries (where the build and the image put it), then the system's paths.</summary>
    private static nint Resolve(string name, System.Reflection.Assembly assembly, DllImportSearchPath? path)
    {
        if (name != Library)
        {
            return 0;
        }

        foreach (var file in Names)
        {
            if (NativeLibrary.TryLoad(Path.Combine(AppContext.BaseDirectory, "Native", file), out var handle))
            {
                return handle;
            }
        }

        return 0;
    }

    private static bool Probe()
    {
        try
        {
            return decoder_size(FrameUs, Timeline.SampleRate) > 0;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return false;
        }
    }

    [DllImport(Library, EntryPoint = "lc3_decoder_size")]
    private static extern uint decoder_size(int dtUs, int srHz);

    [DllImport(Library, EntryPoint = "lc3_setup_decoder")]
    private static extern nint setup_decoder(int dtUs, int srHz, int srPcmHz, nint memory);

    [DllImport(Library, EntryPoint = "lc3_decode")]
    private static extern int decode(nint decoder, byte* input, int nbytes, int format, short* pcm, int stride);
}
