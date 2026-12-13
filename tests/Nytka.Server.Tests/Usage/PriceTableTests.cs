using Nytka.Server.Usage;

namespace Nytka.Server.Tests.Usage;

public class PriceTableTests
{
    [Fact]
    public void The_default_names_no_engine_so_it_holds_no_price()
    {
        Assert.Null(PriceTable.Validate(PriceTable.Default));
        Assert.Null(PriceTable.Parse(PriceTable.Default).RateOf("soniox"));
        Assert.Null(PriceTable.Parse(PriceTable.Default).PriceOf("anything"));
    }

    [Fact]
    public void A_request_costs_its_context_its_audio_and_its_text()
    {
        var rate = PriceTable.Parse(TestPrices.Json).RateOf("soniox")!.Value;

        // 390 × $4/M + 12 s × 30,000/h × $2/M + 300 / 3 × $5/M
        Assert.Equal(0.00156m + 0.0002m + 0.0005m, rate.Cost(12_000, 300));
    }

    [Fact]
    public void Engines_match_in_any_case_and_an_unnamed_one_is_unknown_not_free()
    {
        var table = PriceTable.Parse("""{"Soniox":{"requestTokens":1000000,"textInUsdPerMillionTokens":2}}""");

        Assert.Equal(2m, table.RateOf("soniox")!.Value.Cost(0, 0));
        Assert.Null(table.RateOf("parakeet"));
    }

    [Fact]
    public void An_engine_named_with_no_prices_is_free_because_the_operator_said_so()
    {
        var rate = PriceTable.Parse("""{"whisper-1":{}}""").RateOf("whisper-1")!.Value;

        Assert.Equal(0m, rate.Cost(3_600_000, 10_000));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("""{"soniox":1}""")]
    [InlineData("""{"soniox":{"audioPerHour":1}}""")]
    [InlineData("""{"soniox":{"requestTokens":-1}}""")]
    [InlineData("""{"soniox":{"requestTokens":"390"}}""")]
    [InlineData("""{" ":{}}""")]
    [InlineData("""{"soniox":{},"SONIOX":{}}""")]
    public void A_table_that_is_not_one_is_refused_and_prices_nothing(string json)
    {
        Assert.NotNull(PriceTable.Validate(json));
        Assert.Null(PriceTable.Parse(json).RateOf("soniox"));
    }

    [Fact]
    public void The_calibration_default_is_valid_and_a_partial_one_is_refused()
    {
        Assert.Null(Calibration.Validate(Calibration.Default));
        Assert.Equal(new Calibration(30000, 390, 3), Calibration.Parse(Calibration.Default));
        Assert.NotNull(Calibration.Validate("""{"audioTokensPerHour":30000}"""));
        Assert.NotNull(Calibration.Validate("""{"audioTokensPerHour":0,"requestTokens":0,"textCharsPerToken":3}"""));
        Assert.NotNull(Calibration.Validate("""{"audioTokensPerHour":1,"requestTokens":0,"textCharsPerToken":3,"usdPerHour":1}"""));
    }

    [Fact]
    public void The_shared_table_rows_match_by_regex_and_a_row_without_async_rates_is_unknown()
    {
        var rows = PriceSource.Parse(
            """{"engines":[{"id":"a","match":["^fake-"],"stt_async":{"audio_input_per_million":1,"text_input_per_million":2}},{"id":"b","match":["^other$","Real"],"stt_async":{"audio_input_per_million":1,"text_input_per_million":2,"text_output_per_million":3}}]}""")!;
        var snapshot = new SourceSnapshot(rows, null, null);

        Assert.Null(snapshot.Find("fake-speech"));
        Assert.Equal(new SourceRate("b", 1, 2, 3), snapshot.Find("real-engine"));
        Assert.Null(snapshot.Find("unlisted"));
        Assert.Null(PriceSource.Parse("""{"models":[]}"""));
        Assert.Null(PriceSource.Parse("not json"));
    }
}
