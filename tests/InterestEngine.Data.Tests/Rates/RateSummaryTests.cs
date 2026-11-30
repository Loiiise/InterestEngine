namespace InterestEngine.Data.Tests.Rates;

// A summary says what a span of years says: average, spread and percentiles, and the range an engine can take for the
// rate, whose middle 80 % is history's middle 80 %. Hand-checked on round rates; Excel's PERCENTILE.INC gives the same
// percentiles.
public class RateSummaryTests
{
    // 1, 2, 3, 4 and 5 % in 2001–2005.
    private static readonly RateSeries Even = Series.Inflation(2001, 0.01m, 0.02m, 0.03m, 0.04m, 0.05m);

    // 1 % to 9 %, and then a crisis year of 50 %, in 2001–2010.
    private static readonly RateSeries Crisis =
        Series.Inflation(2001, 0.01m, 0.02m, 0.03m, 0.04m, 0.05m, 0.06m, 0.07m, 0.08m, 0.09m, 0.50m);

    [Fact]
    public void A_summary_covers_every_year_unless_told_otherwise()
    {
        var summary = Even.Summarize();

        summary.FromYear.ShouldBe(2001);
        summary.ToYear.ShouldBe(2005);
        summary.Count.ShouldBe(5);
    }

    [Fact]
    public void The_average_is_the_mean_of_the_years() => Even.Summarize().Average.ShouldBe(0.03m);

    [Fact]
    public void The_compounded_rate_compounds_to_what_the_years_did_together() =>
        // (1.01 × 1.02 × 1.03 × 1.04 × 1.05)^(1/5) − 1
        Even.Summarize().Compounded.ShouldBeApproximately(0.029902901637243365565753637846m);

    [Fact]
    public void The_standard_deviation_is_that_of_a_sample() =>
        // √((0.02² + 0.01² + 0 + 0.01² + 0.02²) / 4)
        Even.Summarize().StandardDeviation.ShouldBeApproximately(0.015811388300841896659994467722m);

    [Fact]
    public void The_lowest_and_highest_are_the_extremes()
    {
        var summary = Crisis.Summarize();

        summary.Lowest.ShouldBe(0.01m);
        summary.Highest.ShouldBe(0.50m);
    }

    [Fact]
    public void The_percentiles_interpolate_between_the_years()
    {
        var summary = Even.Summarize();

        summary.Percentile10.ShouldBe(0.014m); // 0.4 of the way from 1 % to 2 %
        summary.Median.ShouldBe(0.03m);
        summary.Percentile90.ShouldBe(0.046m); // 0.6 of the way from 4 % to 5 %
    }

    [Fact]
    public void The_suggested_range_puts_the_middle_80_percent_where_history_had_it()
    {
        // P10 1.9 %, P90 13.1 %: an eighth of the 11.2 points between them on either side.
        var summary = Crisis.Summarize();

        summary.Percentile10.ShouldBe(0.019m);
        summary.Percentile90.ShouldBe(0.131m);
        summary.SuggestedRange.ShouldBe(Rate.Range(0.005m, 0.145m));
    }

    [Fact]
    public void Evenly_spread_years_suggest_their_own_extremes() =>
        Even.Summarize().SuggestedRange.ShouldBe(Rate.Range(0.01m, 0.05m));

    [Fact]
    public void A_crisis_year_stretches_the_suggestion_less_than_the_spread_would()
    {
        var summary = Crisis.Summarize();
        var sameSpread = summary.Average + (decimal)Math.Sqrt(3) * summary.StandardDeviation;

        summary.SuggestedRange.Maximum.ShouldBeLessThan(sameSpread);
    }

    [Fact]
    public void A_rate_that_never_changed_suggests_itself()
    {
        var summary = Series.Savings(2003, 0.02m, 0.02m, 0.02m).Summarize();

        summary.StandardDeviation.ShouldBe(0m);
        summary.SuggestedRange.ShouldBe(Rate.Fixed(0.02m));
    }

    [Fact]
    public void Negative_rates_count_as_they_are()
    {
        var summary = Series.Savings(2020, -0.01m, 0m, 0.01m).Summarize();

        summary.Average.ShouldBe(0m);
        summary.Lowest.ShouldBe(-0.01m);
        // (0.99 × 1 × 1.01)^(1/3) − 1
        summary.Compounded.ShouldBeApproximately(-0.000033334444506176955034317027m);
    }

    [Fact]
    public void A_span_counts_only_its_own_years()
    {
        var summary = Even.Summarize(2002, 2004);

        summary.FromYear.ShouldBe(2002);
        summary.ToYear.ShouldBe(2004);
        summary.Count.ShouldBe(3);
        summary.Average.ShouldBe(0.03m);
        summary.Lowest.ShouldBe(0.02m);
        summary.Highest.ShouldBe(0.04m);
    }

    [Fact]
    public void A_span_that_reaches_past_the_series_reports_the_years_it_has()
    {
        var summary = Even.Summarize(1990, 2003);

        summary.FromYear.ShouldBe(2001);
        summary.ToYear.ShouldBe(2003);
        summary.Count.ShouldBe(3);
    }

    [Fact]
    public void Either_end_of_a_span_may_be_left_open()
    {
        Even.Summarize(fromYear: 2003).ShouldBe(Even.Summarize(2003, 2005));
        Even.Summarize(toYear: 2003).ShouldBe(Even.Summarize(2001, 2003));
    }

    [Fact]
    public void A_gap_isnt_counted()
    {
        var summary = Series.With(RateKind.Inflation, (2001, 0.01m), (2002, 0.02m), (2004, 0.06m)).Summarize();

        summary.FromYear.ShouldBe(2001);
        summary.ToYear.ShouldBe(2004);
        summary.Count.ShouldBe(3);
        summary.Average.ShouldBe(0.03m);
    }

    [Fact]
    public void A_span_that_ends_before_it_starts_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Even.Summarize(2004, 2002));

    [Theory]
    [InlineData(2003, 2003)] // one year
    [InlineData(2010, 2020)] // none
    public void A_span_of_fewer_than_two_years_is_rejected(int fromYear, int toYear) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Even.Summarize(fromYear, toYear));

    [Fact]
    public void A_series_of_one_year_cant_be_summarized() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Series.Savings(2003, 0.02m).Summarize());
}
