namespace InterestEngine.Data.Tests.Rates;

// The files are made from the Eurostat and ECB databases. The countries' own statistics offices and central banks, and the
// ECB's reports, publish yearly figures of their own; every file must agree with them within a tenth of a point, which
// checks the download and the averaging independently.
public class PublishedRatesTests
{
    /// <summary>How far a file may be from a publication: a tenth of a percentage point.</summary>
    private const decimal Margin = 0.001m;

    public static TheoryData<PublishedRate> Figures => [.. PublishedRates.All];

    [Theory]
    [MemberData(nameof(Figures))]
    public void Every_file_agrees_with_what_was_published(PublishedRate published)
    {
        var rate = RateHistory.Series(published.Country, published.Kind).In(published.Year);

        rate.ShouldNotBeNull();
        Math.Abs(rate.Value - published.Rate).ShouldBeLessThanOrEqualTo(Margin, $"{published.Source}: {published.Url}");
    }

    [Fact]
    public void Every_country_with_a_history_has_published_figures() =>
        PublishedRates.All.Select(figure => figure.Country).Distinct().Order().ShouldBe(RateHistory.Countries);

    [Fact]
    public void Every_published_figure_names_its_source()
    {
        foreach (var figure in PublishedRates.All)
        {
            figure.Source.ShouldNotBeNullOrWhiteSpace();
            figure.Url.ShouldStartWith("https://");
        }
    }
}
