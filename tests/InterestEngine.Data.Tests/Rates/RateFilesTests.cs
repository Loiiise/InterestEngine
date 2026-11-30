namespace InterestEngine.Data.Tests.Rates;

// Every series of every file: it covers the years the coverage lists, ends with the last complete year, names its
// sources, has notes in English and Dutch, and holds rates an engine can take.
public class RateFilesTests
{
    public static TheoryData<Country, RateKind> EverySeries => [.. RateCoverage.All];

    public static TheoryData<Country, RateKind> EveryInterestSeries =>
        [.. RateCoverage.All.Where(series => series.Kind != RateKind.Inflation)];

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Every_series_covers_its_years(Country country, RateKind kind) =>
        RateHistory.Series(country, kind).Years.Select(year => year.Year).ShouldBe(RateCoverage.Years(country, kind));

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Every_series_ends_with_the_last_complete_year_it_was_published_for(Country country, RateKind kind)
    {
        var series = RateHistory.Series(country, kind);

        series.LastYear.ShouldBe(RateCoverage.LastYearOf(country, kind));
        series.LastYear.ShouldBeLessThan(series.KnownOn.Year);
    }

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Every_series_is_known_on_the_day_of_the_download(Country country, RateKind kind) =>
        RateHistory.Series(country, kind).KnownOn.ShouldBe(RateCoverage.KnownOn);

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Inflation_starts_in_1999_at_the_earliest_and_interest_rates_in_2003(Country country, RateKind kind) =>
        RateHistory.Series(country, kind).FirstYear.ShouldBeGreaterThanOrEqualTo(kind == RateKind.Inflation ? 1999 : 2003);

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Every_rate_is_plausible(Country country, RateKind kind)
    {
        foreach (var year in RateHistory.Series(country, kind).Years)
        {
            year.Rate.ShouldBeInRange(-0.05m, 0.50m, $"{country} {kind} {year.Year}");
        }
    }

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Every_series_names_its_sources(Country country, RateKind kind)
    {
        var sources = RateHistory.Series(country, kind).Sources;

        sources.ShouldNotBeEmpty();
        foreach (var source in sources)
        {
            source.Title.ShouldNotBeNullOrWhiteSpace();
            source.Url.ShouldStartWith("https://");
        }
    }

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Every_series_has_notes_in_English_and_Dutch(Country country, RateKind kind)
    {
        var notes = RateHistory.Series(country, kind).Notes;

        notes.ShouldNotBeEmpty();
        foreach (var note in notes)
        {
            note.En.ShouldNotBeNullOrWhiteSpace();
            note.Nl.ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void Every_series_can_be_summarized(Country country, RateKind kind)
    {
        var summary = RateHistory.Series(country, kind).Summarize();

        summary.Count.ShouldBe(RateCoverage.Years(country, kind).Count);
        summary.SuggestedRange.Minimum.ShouldBeGreaterThan(-1m);
    }

    [Theory]
    [MemberData(nameof(EveryInterestSeries))]
    public void Every_interest_rate_has_a_movement(Country country, RateKind kind) =>
        Should.NotThrow(() => RateHistory.Movement(country, kind));
}
