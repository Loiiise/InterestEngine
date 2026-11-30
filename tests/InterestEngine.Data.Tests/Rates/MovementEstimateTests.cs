namespace InterestEngine.Data.Tests.Rates;

// The estimate takes history the way the random scenario moves rates: positions that keep part of themselves every year
// (persistence) and take shocks an interest rate partly shares with inflation (correlation). Checked on series whose
// answer is known by construction, and on long series generated the way the scenario moves.
public class MovementEstimateTests
{
    // Twelve years of inflation that go up and down, with no rate twice.
    private static readonly RateSeries Inflation = Series.Inflation(
        2001, 0.021m, 0.034m, 0.052m, 0.041m, 0.013m, 0.018m, 0.027m, 0.045m, 0.009m, 0.030m, 0.038m, 0.024m);

    public static TheoryData<double, double> KnownMovements => new()
    {
        { 0.8, 0.7 },
        { 0.5, 0.0 },
        { 0.3, -0.4 },
        { 0.95, 0.9 },
    };

    [Fact]
    public void A_rate_that_moves_with_inflation_has_a_correlation_of_1()
    {
        var interest = Series.Of(RateKind.Savings, 2001, [.. Inflation.Years.Select(year => 2 * year.Rate + 0.01m)]);

        MovementEstimate.Of(Inflation, interest).Correlation.ShouldBe(1m);
    }

    [Fact]
    public void A_rate_that_moves_against_inflation_has_a_correlation_of_minus_1()
    {
        var interest = Series.Of(RateKind.Savings, 2001, [.. Inflation.Years.Select(year => 0.10m - year.Rate)]);

        MovementEstimate.Of(Inflation, interest).Correlation.ShouldBe(-1m);
    }

    [Fact]
    public void Rates_that_jump_back_every_year_have_no_persistence()
    {
        var inflation = Series.Inflation(2001, 0.01m, 0.03m, 0.01m, 0.03m, 0.01m, 0.03m, 0.01m, 0.03m, 0.01m, 0.03m);
        var interest = Series.Savings(2001, 0.02m, 0.04m, 0.02m, 0.04m, 0.02m, 0.04m, 0.02m, 0.04m, 0.02m, 0.04m);

        var movement = MovementEstimate.Of(inflation, interest);

        movement.Persistence.ShouldBe(0m);
        movement.Correlation.ShouldBe(1m);
    }

    [Fact]
    public void Rates_that_keep_rising_are_persistent()
    {
        var inflation = Series.Inflation(2001, [.. Enumerable.Range(1, 20).Select(year => year / 1000m)]);
        var interest = Series.Savings(2001, [.. Enumerable.Range(1, 20).Select(year => 0.02m + year / 500m)]);

        MovementEstimate.Of(inflation, interest).Persistence.ShouldBeGreaterThan(0.9m);
    }

    [Theory]
    [MemberData(nameof(KnownMovements))]
    public void Rates_generated_as_the_scenario_moves_them_give_back_their_movement(double persistence, double correlation)
    {
        var (inflation, interest) = Series.Moving(persistence, correlation, years: 4000, seed: 7);

        var movement = MovementEstimate.Of(inflation, interest);

        ((double)movement.Persistence).ShouldBe(persistence, 0.03);
        ((double)movement.Correlation).ShouldBe(correlation, 0.05);
    }

    [Fact]
    public void Only_the_years_both_rates_have_count()
    {
        var (inflation, interest) = Series.Moving(0.6, 0.4, years: 30, seed: 3);
        var shorter = Series.Between(interest, 1004, 1025);

        MovementEstimate.Of(inflation, shorter).ShouldBe(MovementEstimate.Of(Series.Between(inflation, 1004, 1025), shorter));
    }

    [Fact]
    public void A_span_counts_only_its_own_years()
    {
        var (inflation, interest) = Series.Moving(0.6, 0.4, years: 30, seed: 3);

        MovementEstimate.Of(inflation, interest, 1005, 1020)
            .ShouldBe(MovementEstimate.Of(Series.Between(inflation, 1005, 1020), Series.Between(interest, 1005, 1020)));
    }

    [Fact]
    public void A_gap_separates_the_years_around_it()
    {
        var (inflation, interest) = Series.Moving(0.6, 0.4, years: 20, seed: 5);

        // The last ten years moved one year on (a gap of one year), two years on (a gap of two), or none (no gap).
        var oneYearGap = MovementEstimate.Of(Moved(inflation, 1), Moved(interest, 1));
        var twoYearGap = MovementEstimate.Of(Moved(inflation, 2), Moved(interest, 2));

        oneYearGap.ShouldBe(twoYearGap);
        oneYearGap.ShouldNotBe(MovementEstimate.Of(inflation, interest));
    }

    [Fact]
    public void A_rate_that_never_changed_shares_no_shocks()
    {
        var inflation = Series.Inflation(2001, [.. Enumerable.Repeat(0.02m, 12)]);
        var interest = Series.Of(RateKind.Savings, 2001, [.. Inflation.Years.Select(year => year.Rate)]);

        MovementEstimate.Of(inflation, interest).Correlation.ShouldBe(0m);
    }

    [Fact]
    public void The_estimate_is_rounded_to_four_decimals()
    {
        var (inflation, interest) = Series.Moving(0.7, 0.3, years: 50, seed: 11);

        var movement = MovementEstimate.Of(inflation, interest);

        movement.Correlation.ShouldBe(Math.Round(movement.Correlation, 4));
        movement.Persistence.ShouldBe(Math.Round(movement.Persistence, 4));
    }

    [Fact]
    public void Three_pairs_of_consecutive_years_are_the_least()
    {
        var interest = Series.Of(RateKind.Savings, 2001, [.. Inflation.Years.Select(year => year.Rate + 0.01m)]);

        Should.NotThrow(() => MovementEstimate.Of(Inflation, interest, 2001, 2004));
        Should.Throw<ArgumentOutOfRangeException>(() => MovementEstimate.Of(Inflation, interest, 2001, 2003));
    }

    [Fact]
    public void A_span_that_ends_before_it_starts_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => MovementEstimate.Of(Inflation, Series.Savings(2001, 0.01m), 2010, 2005));

    [Fact]
    public void The_series_must_be_inflation_and_an_interest_rate()
    {
        var interest = Series.Of(RateKind.MortgageFixed5To10Years, 2001, [.. Inflation.Years.Select(year => year.Rate)]);

        Should.Throw<ArgumentException>(() => MovementEstimate.Of(interest, Inflation));
        Should.Throw<ArgumentException>(() => MovementEstimate.Of(Inflation, Inflation));
        Should.Throw<ArgumentException>(() => MovementEstimate.Of(interest, interest));
    }

    [Fact]
    public void Missing_series_are_rejected()
    {
        Should.Throw<ArgumentNullException>(() => MovementEstimate.Of(null!, Series.Savings(2001, 0.01m)));
        Should.Throw<ArgumentNullException>(() => MovementEstimate.Of(Inflation, null!));
    }

    [Fact]
    public void One_pair_pooled_is_its_own_estimate()
    {
        var (inflation, interest) = Series.Moving(0.6, 0.4, years: 30, seed: 3);

        MovementEstimate.Pooled([(inflation, interest)]).ShouldBe(MovementEstimate.Of(inflation, interest));
        MovementEstimate.Pooled([(inflation, interest)], 1005, 1020).ShouldBe(MovementEstimate.Of(inflation, interest, 1005, 1020));
    }

    [Fact]
    public void A_pair_counted_twice_changes_nothing()
    {
        var (inflation, interest) = Series.Moving(0.6, 0.4, years: 30, seed: 3);

        MovementEstimate.Pooled([(inflation, interest), (inflation, interest)]).ShouldBe(MovementEstimate.Of(inflation, interest));
    }

    [Fact]
    public void Every_pair_ranks_its_own_years()
    {
        // The second pair is the first at another level: the same positions, so nothing changes.
        var (inflation, interest) = Series.Moving(0.6, 0.4, years: 30, seed: 3);
        var higher = (Series.Shifted(inflation, 0.05m), Series.Shifted(interest, 0.03m));

        MovementEstimate.Pooled([(inflation, interest), higher]).ShouldBe(MovementEstimate.Of(inflation, interest));
    }

    [Fact]
    public void Pairs_too_short_alone_count_together()
    {
        // Two pairs of three years: two pairs of consecutive years each, four together.
        var first = (Series.Inflation(2001, 0.01m, 0.03m, 0.02m), Series.Savings(2001, 0.02m, 0.03m, 0.01m));
        var second = (Series.Inflation(2010, 0.02m, 0.01m, 0.04m), Series.Savings(2010, 0.01m, 0.02m, 0.03m));

        Should.Throw<ArgumentOutOfRangeException>(() => MovementEstimate.Pooled([first]));
        Should.NotThrow(() => MovementEstimate.Pooled([first, second]));
    }

    [Fact]
    public void Pooling_nothing_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => MovementEstimate.Pooled([]));

    [Fact]
    public void Pooled_pairs_are_checked_as_one_pair_is()
    {
        var interest = Series.Savings(2001, [.. Inflation.Years.Select(year => year.Rate)]);

        Should.Throw<ArgumentNullException>(() => MovementEstimate.Pooled(null!));
        Should.Throw<ArgumentNullException>(() => MovementEstimate.Pooled([(Inflation, null!)]));
        Should.Throw<ArgumentException>(() => MovementEstimate.Pooled([(interest, Inflation)]));
        Should.Throw<ArgumentOutOfRangeException>(() => MovementEstimate.Pooled([(Inflation, interest)], 2010, 2005));
    }

    /// <summary>The series with its second half moved <paramref name="years"/> later.</summary>
    private static RateSeries Moved(RateSeries series, int years)
    {
        var half = series.Years.Count / 2;
        return new RateSeries(
            series.Country,
            series.Kind,
            series.Years.Select((year, index) => index < half ? year : year with { Year = year.Year + years }),
            series.KnownOn,
            series.Sources,
            series.Notes);
    }
}
