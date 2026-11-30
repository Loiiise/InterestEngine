namespace InterestEngine.Data.Tests.Rates;

// A few years of every Dutch and euro-area series, as the download gave them (HICP as Eurostat publishes it, ECB rates as
// the average of twelve months), and what the Dutch and euro-area inflation since 1999 suggest.
public class DutchAndEuroAreaRatesTests
{
    public static TheoryData<Country, RateKind, int, decimal> Figures => new()
    {
        { Country.Netherlands, RateKind.Inflation, 1999, 0.02m },
        { Country.Netherlands, RateKind.Inflation, 2016, 0.001m },
        { Country.Netherlands, RateKind.Inflation, 2022, 0.116m },
        { Country.Netherlands, RateKind.Savings, 2003, 0.02841m },
        { Country.Netherlands, RateKind.Savings, 2022, -0.00009m },
        { Country.Netherlands, RateKind.Savings, 2025, 0.01346m },
        { Country.Netherlands, RateKind.MortgageVariable, 2008, 0.05572m },
        { Country.Netherlands, RateKind.MortgageFixed1To5Years, 2021, 0.01621m },
        { Country.Netherlands, RateKind.MortgageFixed5To10Years, 2023, 0.03722m },
        { Country.Netherlands, RateKind.MortgageFixedOver10Years, 2003, 0.05285m },
        { Country.Netherlands, RateKind.MortgageFixedOver10Years, 2021, 0.01795m },
        { Country.EuropeanUnion, RateKind.Inflation, 2009, 0.003m },
        { Country.EuropeanUnion, RateKind.Inflation, 2022, 0.084m },
        { Country.EuropeanUnion, RateKind.Savings, 2008, 0.02811m },
        { Country.EuropeanUnion, RateKind.MortgageVariable, 2021, 0.0131m },
        { Country.EuropeanUnion, RateKind.MortgageFixedOver10Years, 2021, 0.01309m },
        { Country.EuropeanUnion, RateKind.ConsumerCredit, 2003, 0.07261m },
        { Country.EuropeanUnion, RateKind.ConsumerCredit, 2025, 0.07452m },
    };

    [Theory]
    [MemberData(nameof(Figures))]
    public void A_year_has_the_rate_of_the_download(Country country, RateKind kind, int year, decimal rate) =>
        RateHistory.Series(country, kind).In(year).ShouldBe(rate);

    [Fact]
    public void Dutch_inflation_since_1999_suggests_0_2_to_4_4_percent()
    {
        var summary = RateHistory.Series(Country.Netherlands, RateKind.Inflation).Summarize();

        summary.FromYear.ShouldBe(1999);
        summary.ToYear.ShouldBe(2025);
        summary.Count.ShouldBe(27);
        summary.Average.ShouldBeApproximately(0.024296296296296296296296296296m);
        summary.Compounded.ShouldBeApproximately(0.024080149911938146466468346620m);
        summary.Median.ShouldBe(0.022m);
        summary.Percentile10.ShouldBe(0.0066m);
        summary.Percentile90.ShouldBe(0.0398m);
        summary.SuggestedRange.ShouldBe(Rate.Range(0.00245m, 0.04395m));
    }

    [Fact]
    public void Euro_area_inflation_since_1999_suggests_0_to_3_3_percent() =>
        RateHistory.Series(Country.EuropeanUnion, RateKind.Inflation).Summarize().SuggestedRange
            .ShouldBe(Rate.Range(-0.0003m, 0.0327m));
}
