namespace Nytka.Server.Tests.Usage;

/// <summary>Operator prices for tests: the numbers are test data, not any vendor's prices.</summary>
public static class TestPrices
{
    public const string Json =
        """{"parakeet":{},"soniox":{"audioTokensPerHour":30000,"audioUsdPerMillionTokens":2,"requestTokens":390,"textInUsdPerMillionTokens":4,"textCharsPerToken":3,"textOutUsdPerMillionTokens":5}}""";

    /// <summary>A shared table (the <c>engines</c> of GET /v1/prices) with one synthetic engine, <c>fake-speech</c>.</summary>
    public const string Table =
        """{"models":[],"engines":[{"id":"fake","match":["^fake-speech$"],"stt_async":{"audio_input_per_million":2,"text_input_per_million":4,"text_output_per_million":5},"source_url":"https://prices.example/fake","as_of":"2026-01-01"}]}""";
}
