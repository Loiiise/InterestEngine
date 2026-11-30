namespace InterestEngine.Data.Tests.Rates;

// A series is one kind of rate of one country, year by year. It keeps what it's made of, oldest first, and gives the rate
// of a year, with gaps where a year's figures weren't complete.
public class RateSeriesTests
{
    private static readonly RateSeries WithAGap = Series.With(RateKind.Inflation, (2001, 0.01m), (2002, 0.02m), (2004, 0.04m));

    [Fact]
    public void A_series_keeps_what_it_is_made_of()
    {
        var series = new RateSeries(
            Country.Belgium,
            RateKind.Savings,
            [new YearRate(2003, 0.02m), new YearRate(2004, 0.025m)],
            Series.KnownOn,
            Series.Sources,
            Series.Notes);

        series.Country.ShouldBe(Country.Belgium);
        series.Kind.ShouldBe(RateKind.Savings);
        series.Years.ShouldBe([new YearRate(2003, 0.02m), new YearRate(2004, 0.025m)]);
        series.KnownOn.ShouldBe(Series.KnownOn);
        series.Sources.ShouldBe(Series.Sources);
        series.Notes.ShouldBe(Series.Notes);
    }

    [Fact]
    public void The_first_and_last_year_are_those_with_a_rate()
    {
        WithAGap.FirstYear.ShouldBe(2001);
        WithAGap.LastYear.ShouldBe(2004);
    }

    [Fact]
    public void A_series_of_one_year_starts_and_ends_in_it()
    {
        var series = Series.Savings(2010, 0.01m);

        series.FirstYear.ShouldBe(2010);
        series.LastYear.ShouldBe(2010);
    }

    [Fact]
    public void A_year_gives_its_rate()
    {
        WithAGap.In(2001).ShouldBe(0.01m);
        WithAGap.In(2002).ShouldBe(0.02m);
        WithAGap.In(2004).ShouldBe(0.04m);
    }

    [Theory]
    [InlineData(2003)] // the gap
    [InlineData(2000)] // before the series
    [InlineData(2005)] // after it
    public void A_year_without_figures_has_no_rate(int year) => WithAGap.In(year).ShouldBeNull();

    [Fact]
    public void Negative_rates_are_kept() => Series.Savings(2022, -0.00009m).In(2022).ShouldBe(-0.00009m);

    [Fact]
    public void A_rate_just_above_minus_100_percent_is_accepted() =>
        Series.Savings(2022, -0.9999m).In(2022).ShouldBe(-0.9999m);

    [Fact]
    public void Changing_the_lists_afterwards_changes_nothing()
    {
        var years = new List<YearRate> { new(2003, 0.02m), new(2004, 0.03m) };
        var sources = new List<Source>(Series.Sources);
        var notes = new List<LocalizedText>(Series.Notes);
        var series = new RateSeries(Country.Netherlands, RateKind.Savings, years, Series.KnownOn, sources, notes);

        years[0] = new YearRate(2003, 0.09m);
        years.Add(new YearRate(2005, 0.04m));
        sources.Clear();
        notes.Clear();

        series.Years.ShouldBe([new YearRate(2003, 0.02m), new YearRate(2004, 0.03m)]);
        series.LastYear.ShouldBe(2004);
        series.Sources.ShouldBe(Series.Sources);
        series.Notes.ShouldBe(Series.Notes);
    }

    [Fact]
    public void Missing_lists_are_rejected()
    {
        YearRate[] years = [new(2003, 0.02m)];

        Should.Throw<ArgumentNullException>(() =>
            new RateSeries(Country.Netherlands, RateKind.Savings, null!, Series.KnownOn, Series.Sources, Series.Notes));
        Should.Throw<ArgumentNullException>(() =>
            new RateSeries(Country.Netherlands, RateKind.Savings, years, Series.KnownOn, null!, Series.Notes));
        Should.Throw<ArgumentNullException>(() =>
            new RateSeries(Country.Netherlands, RateKind.Savings, years, Series.KnownOn, Series.Sources, null!));
    }

    [Fact]
    public void Missing_items_are_rejected()
    {
        YearRate[] years = [new(2003, 0.02m)];

        Should.Throw<ArgumentNullException>(() =>
            new RateSeries(Country.Netherlands, RateKind.Savings, [new(2003, 0.02m), null!], Series.KnownOn, Series.Sources, Series.Notes));
        Should.Throw<ArgumentNullException>(() =>
            new RateSeries(Country.Netherlands, RateKind.Savings, years, Series.KnownOn, [null!], Series.Notes));
        Should.Throw<ArgumentNullException>(() =>
            new RateSeries(Country.Netherlands, RateKind.Savings, years, Series.KnownOn, Series.Sources, [null!]));
    }

    [Fact]
    public void A_series_without_years_is_rejected() =>
        Should.Throw<ArgumentException>(() =>
            new RateSeries(Country.Netherlands, RateKind.Savings, [], Series.KnownOn, Series.Sources, Series.Notes));

    [Fact]
    public void Years_out_of_order_are_rejected() =>
        Should.Throw<ArgumentException>(() => Series.With(RateKind.Savings, (2004, 0.02m), (2003, 0.02m)));

    [Fact]
    public void A_year_that_comes_twice_is_rejected() =>
        Should.Throw<ArgumentException>(() => Series.With(RateKind.Savings, (2003, 0.02m), (2003, 0.03m)));

    [Theory]
    [InlineData(-1)]
    [InlineData(-1.5)]
    public void A_rate_of_minus_100_percent_or_below_is_rejected(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Series.Savings(2003, 0.02m, rate));

    [Fact]
    public void An_undefined_country_or_kind_is_rejected()
    {
        YearRate[] years = [new(2003, 0.02m)];

        Should.Throw<ArgumentOutOfRangeException>(() =>
            new RateSeries((Country)999, RateKind.Savings, years, Series.KnownOn, Series.Sources, Series.Notes));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new RateSeries(Country.Netherlands, (RateKind)999, years, Series.KnownOn, Series.Sources, Series.Notes));
    }
}
