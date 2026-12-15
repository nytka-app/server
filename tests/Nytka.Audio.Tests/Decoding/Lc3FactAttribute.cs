using Nytka.Audio.Decoding;

namespace Nytka.Audio.Tests.Decoding;

/// <summary>
/// A test that needs liblc3 beside the binaries (scripts/fetch-liblc3.sh, then build). It is skipped with a message
/// when the library is missing, unless <c>NYTKA_REQUIRE_LC3</c> is set, as CI sets it, so a broken fetch fails the
/// build instead of skipping the tests.
/// </summary>
public sealed class Lc3FactAttribute : FactAttribute
{
    public Lc3FactAttribute()
    {
        if (!Lc3FrameDecoder.IsLibraryAvailable() && Environment.GetEnvironmentVariable("NYTKA_REQUIRE_LC3") is null)
        {
            Skip = "No liblc3 beside the test binaries; run scripts/fetch-liblc3.sh and build again.";
        }
    }
}
