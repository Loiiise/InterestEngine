namespace InterestEngine.Core.Tests;

// The random scenario under a RateMovement. The deterministic tests run on a StubRandomSource and check against the
// decimal Normal oracle or against each other; the statistical ones are seeded, so deterministic too.
public class MovingRatesTests
{
    private static readonly Rate UpToTenPercent = Rate.Range(0m, 0.1m);

    // Correlation 0.6 and persistence 0.6 make both √(1 - 0.6²) factors exactly 0.8.
    private static readonly RateMovement Simple = new() { Correlation = 0.6m, Persistence = 0.6m };

    // A few periods of draws: each period the interest rate's own shock, then inflation's.
    private static readonly decimal[] Fractions = [0.1m, 0.9m, 0.3m, 0.6m, 0.8m, 0.2m, 0.45m, 0.7m];

    private static readonly InterestEngineOptions RangedOptions = new()
    {
        Period = Period.Year,
        InterestRate = Rate.Range(0.01m, 0.07m),
        InflationRate = Rate.Range(0m, 0.04m),
    };

    public static TheoryData<decimal, decimal> Movements => new()
    {
        { 0.7m, 0.8m },
        { 1m, 1m },
        { -1m, 0.3m },
        { 0.5m, 0m },
        { 0m, 1m },
    };

    [Theory]
    [MemberData(nameof(Movements))]
    public void A_fraction_of_one_half_keeps_both_rates_at_their_midpoints(decimal correlation, decimal persistence)
    {
        var path = RandomPath(new StubRandomSource(0.5m), Movement(correlation, persistence));

        for (var period = 0; period < 5; period++)
        {
            path.Next(Rate.Range(0.013m, 0.087m), Rate.Range(-0.01m, 0.045m))
                .ShouldBe(new PeriodRates(0.05m, 0.0175m));
        }
    }

    [Fact]
    public void Hidden_positions_follow_the_movement()
    {
        var path = RandomPath(new StubRandomSource(0.3m, 0.8m, 0.65m, 0.1m, 0.5m), Simple);

        var rates = Enumerable.Range(0, 3).Select(_ => path.Next(UpToTenPercent, UpToTenPercent)).ToArray();

        // The first period starts fresh. Later periods keep 0.6 of their position and add 0.8 of a new shock, which
        // the interest rate shares with inflation by 0.6. A fraction of one half is no shock at all.
        var inflation1 = Normal.InverseCdf(0.8m);
        var interest1 = 0.6m * inflation1 + 0.8m * Normal.InverseCdf(0.3m);
        var inflation2 = 0.6m * inflation1 + 0.8m * Normal.InverseCdf(0.1m);
        var interest2 = 0.6m * interest1 + 0.8m * (0.6m * Normal.InverseCdf(0.1m) + 0.8m * Normal.InverseCdf(0.65m));
        AssertPositions(rates[0], interest1, inflation1);
        AssertPositions(rates[1], interest2, inflation2);
        AssertPositions(rates[2], 0.6m * interest2, 0.6m * inflation2);
    }

    [Fact]
    public void At_correlation_1_interest_takes_the_same_position_as_inflation()
    {
        var path = RandomPath(new StubRandomSource(Fractions), Movement(1m, 0.5m));

        for (var period = 0; period < 4; period++)
        {
            var rates = path.Next(UpToTenPercent, UpToTenPercent);
            rates.InterestRate.ShouldBe(rates.InflationRate);
        }
    }

    [Fact]
    public void At_correlation_minus_1_interest_takes_the_mirrored_position()
    {
        var path = RandomPath(new StubRandomSource(Fractions), Movement(-1m, 0.5m));

        for (var period = 0; period < 4; period++)
        {
            var rates = path.Next(UpToTenPercent, UpToTenPercent);
            (rates.InterestRate + rates.InflationRate).ShouldBe(0.1m, 1e-15m);
        }
    }

    [Fact]
    public void At_persistence_1_a_path_keeps_its_first_rates()
    {
        var path = RandomPath(new StubRandomSource(Fractions), Movement(0.7m, 1m));
        var first = path.Next(UpToTenPercent, UpToTenPercent);

        for (var period = 0; period < 3; period++)
        {
            path.Next(UpToTenPercent, UpToTenPercent).ShouldBe(first);
        }
    }

    [Fact]
    public void The_first_period_draws_fresh_positions_over_the_whole_range()
    {
        // Without correlation each position is the normal distribution of its own shock, which maps the fraction back.
        var rates = RandomPath(new StubRandomSource(0.15m, 0.85m), Movement(0m, 1m))
            .Next(UpToTenPercent, UpToTenPercent);

        rates.InterestRate.ShouldBe(0.015m, 1e-15m);
        rates.InflationRate.ShouldBe(0.085m, 1e-15m);
    }

    [Fact]
    public void At_persistence_0_nothing_carries_over_to_the_next_period()
    {
        // The same fractions in every period give the same rates in every period.
        var path = RandomPath(new StubRandomSource(0.2m), Movement(0.7m, 0m));
        var first = path.Next(UpToTenPercent, UpToTenPercent);

        for (var period = 0; period < 3; period++)
        {
            path.Next(UpToTenPercent, UpToTenPercent).ShouldBe(first);
        }
    }

    [Fact]
    public void Persistence_is_per_year_so_twelve_months_fade_as_much_as_one_year()
    {
        var yearly = RandomPath(new StubRandomSource(0.3m, 0.8m, 0.5m), Simple, Period.Year);
        var monthly = RandomPath(new StubRandomSource(0.3m, 0.8m, 0.5m), Simple, Period.Month);

        var secondYear = Enumerable.Range(0, 2).Select(_ => yearly.Next(UpToTenPercent, UpToTenPercent)).Last();
        var thirteenthMonth = Enumerable.Range(0, 13).Select(_ => monthly.Next(UpToTenPercent, UpToTenPercent)).Last();

        thirteenthMonth.InterestRate.ShouldBe(secondYear.InterestRate, 1e-13m);
        thirteenthMonth.InflationRate.ShouldBe(secondYear.InflationRate, 1e-13m);
    }

    [Fact]
    public void Positions_keep_moving_through_a_period_with_a_fixed_rate()
    {
        // A fixed interest rate in the second period still draws both shocks, so the third period is the same as
        // without it.
        var allRanged = RandomPath(new StubRandomSource(Fractions), Simple);
        var withFixed = RandomPath(new StubRandomSource(Fractions), Simple);

        withFixed.Next(UpToTenPercent, UpToTenPercent).ShouldBe(allRanged.Next(UpToTenPercent, UpToTenPercent));
        var ranged = allRanged.Next(UpToTenPercent, UpToTenPercent);
        withFixed.Next(Rate.Fixed(0.04m), UpToTenPercent).ShouldBe(new PeriodRates(0.04m, ranged.InflationRate));
        withFixed.Next(UpToTenPercent, UpToTenPercent).ShouldBe(allRanged.Next(UpToTenPercent, UpToTenPercent));
    }

    [Fact]
    public void Every_path_has_its_own_positions()
    {
        // At persistence 1 a path keeps its first rates, so taking turns shows whose draws each path kept.
        var selector = new ScenarioRateSelector(
            Scenario.Random,
            new StubRandomSource(0.1m, 0.1m, 0.9m, 0.9m, 0.5m),
            Movement(0m, 1m));
        var first = selector.StartPath(Period.Year);
        var second = selector.StartPath(Period.Year);

        var low = first.Next(UpToTenPercent, UpToTenPercent);
        var high = second.Next(UpToTenPercent, UpToTenPercent);

        low.InterestRate.ShouldBeLessThan(0.05m);
        high.InterestRate.ShouldBeGreaterThan(0.05m);
        first.Next(UpToTenPercent, UpToTenPercent).ShouldBe(low);
        second.Next(UpToTenPercent, UpToTenPercent).ShouldBe(high);
    }

    [Fact]
    public void Fractions_at_the_ends_map_to_the_ends_of_the_range_without_leaving_it()
    {
        // Zero and the largest fraction a SystemRandomSource returns, in turns, so every period gets both.
        const decimal almostOne = 0.999999999999999999m;
        var path = RandomPath(
            new StubRandomSource(0m, almostOne, almostOne, 0m, 0m, almostOne, almostOne, 0m),
            Movement(0m, 0.5m));

        var first = path.Next(UpToTenPercent, UpToTenPercent);
        first.InterestRate.ShouldBe(0m, 1e-12m);
        first.InflationRate.ShouldBe(0.1m, 1e-12m);
        for (var period = 0; period < 5; period++)
        {
            var rates = path.Next(UpToTenPercent, UpToTenPercent);
            rates.InterestRate.ShouldBeInRange(0m, 0.1m);
            rates.InflationRate.ShouldBeInRange(0m, 0.1m);
        }
    }

    [Fact]
    public void Under_the_default_movement_each_rate_stays_evenly_spread_over_its_range()
    {
        var (interest, inflation) = Sample(RateMovement.Default);

        foreach (var positions in new[] { interest, inflation })
        {
            var all = positions.SelectMany(path => path).ToArray();
            for (var quarter = 0; quarter < 4; quarter++)
            {
                var share = all.Count(position => Math.Min((int)(position * 4), 3) == quarter) / (double)all.Length;
                share.ShouldBe(0.25, 0.05);
            }
        }
    }

    [Fact]
    public void Under_the_default_movement_interest_follows_inflation()
    {
        var (interest, inflation) = Sample(RateMovement.Default);

        // Positions whose hidden values correlate by ρ correlate by (6 / π) asin(ρ / 2): 0.19 for 0.2.
        Correlation(interest.SelectMany(path => path), inflation.SelectMany(path => path))
            .ShouldBe(6 / Math.PI * Math.Asin(0.2 / 2), 0.05);
    }

    [Fact]
    public void Under_the_default_movement_rates_keep_part_of_where_they_were()
    {
        var (interest, inflation) = Sample(RateMovement.Default);

        // A year apart, positions whose hidden values keep φ of themselves correlate by (6 / π) asin(φ / 2): 0.58 for
        // a persistence of 0.6.
        foreach (var positions in new[] { interest, inflation })
        {
            Correlation(positions.SelectMany(path => path[..^1]), positions.SelectMany(path => path[1..]))
                .ShouldBe(6 / Math.PI * Math.Asin(0.6 / 2), 0.05);
        }
    }

    [Fact]
    public void Independent_rates_are_unrelated_to_each_other_and_to_the_year_before()
    {
        var (interest, inflation) = Sample(RateMovement.Independent);

        Correlation(interest.SelectMany(path => path), inflation.SelectMany(path => path)).ShouldBe(0, 0.05);
        Correlation(inflation.SelectMany(path => path[..^1]), inflation.SelectMany(path => path[1..]))
            .ShouldBe(0, 0.05);
    }

    [Theory]
    [MemberData(nameof(Movements))]
    public void Every_run_stays_between_the_minimum_and_maximum_scenarios_whatever_the_movement(
        decimal correlation,
        decimal persistence)
    {
        var engine = new ScenarioInterestEngine(
            new InterestEngineOptions
            {
                Period = Period.Year,
                InterestRate = Rate.Range(-0.02m, 0.08m),
                InflationRate = Rate.Range(-0.01m, 0.06m),
            },
            new SystemRandomSource(seed: 1),
            new RandomScenarioOptions { Runs = 20, Movement = Movement(correlation, persistence) });
        var inputs = Enumerable.Repeat(new PeriodInput { AdjustmentAtStart = 100m }, 30).ToArray();

        foreach (var result in engine.CalculatePeriods(1_000m, inputs))
        {
            var nominal = result.RandomRuns.Distribution(run => run.ClosingBalance.Nominal);
            var real = result.RandomRuns.Distribution(run => run.ClosingBalance.Real);

            nominal.Lowest.ShouldBeGreaterThanOrEqualTo(result.Minimum.ClosingBalance.Nominal);
            nominal.Highest.ShouldBeLessThanOrEqualTo(result.Maximum.ClosingBalance.Nominal);
            real.Lowest.ShouldBeGreaterThanOrEqualTo(result.Minimum.ClosingBalance.Real);
            real.Highest.ShouldBeLessThanOrEqualTo(result.Maximum.ClosingBalance.Real);
        }
    }

    [Fact]
    public void The_engine_passes_the_movement_in_its_options_to_the_random_scenario()
    {
        var movement = Movement(0.2m, 0.3m);
        var selectors = new List<ScenarioRateSelector>();

        _ = new ScenarioInterestEngine<PeriodResult>(
            selector =>
            {
                selectors.Add(selector.ShouldBeOfType<ScenarioRateSelector>());
                return new StandardInterestEngine(RangedOptions, selector);
            },
            randomOptions: new RandomScenarioOptions { Movement = movement });

        selectors.Single(selector => selector.Scenario == Scenario.Random).Movement.ShouldBeSameAs(movement);
    }

    [Fact]
    public void A_second_calculation_starts_from_fresh_positions()
    {
        // At persistence 1 every run keeps its first rates, so a run that carried on from the first calculation would
        // repeat them.
        var engine = new ScenarioInterestEngine(
            RangedOptions,
            new SystemRandomSource(seed: 3),
            new RandomScenarioOptions { Runs = 2, Movement = Movement(0.5m, 1m) });

        var first = engine.CalculatePeriods(1_000m, 3);
        var second = engine.CalculatePeriods(1_000m, 3);

        foreach (var results in new[] { first, second })
        foreach (var run in new[] { 0, 1 })
        {
            results.Select(result => result.RandomRuns[run].InterestRate).Distinct().Count().ShouldBe(1);
        }

        second[0].RandomRuns[0].InterestRate.ShouldNotBe(first[0].RandomRuns[0].InterestRate);
    }

    private static IRatePath RandomPath(IRandomSource randomSource, RateMovement movement, Period period = Period.Year) =>
        new ScenarioRateSelector(Scenario.Random, randomSource, movement).StartPath(period);

    private static RateMovement Movement(decimal correlation, decimal persistence) =>
        new() { Correlation = correlation, Persistence = persistence };

    /// <summary>Checks the rates of a period in the range from 0 to 10 %, where a rate is a tenth of its position.</summary>
    private static void AssertPositions(PeriodRates rates, decimal interest, decimal inflation)
    {
        (rates.InterestRate * 10m).ShouldBe(Normal.Cdf(interest), 1e-12m);
        (rates.InflationRate * 10m).ShouldBe(Normal.Cdf(inflation), 1e-12m);
    }

    /// <summary>The positions of both rates, from 0 to 1, in each of 400 seeded paths of 30 years.</summary>
    private static (double[][] Interest, double[][] Inflation) Sample(RateMovement movement)
    {
        var selector = new ScenarioRateSelector(Scenario.Random, new SystemRandomSource(seed: 11), movement);
        var unit = Rate.Range(0m, 1m);
        var interest = new double[400][];
        var inflation = new double[400][];
        for (var path = 0; path < interest.Length; path++)
        {
            var ratePath = selector.StartPath(Period.Year);
            interest[path] = new double[30];
            inflation[path] = new double[30];
            for (var year = 0; year < 30; year++)
            {
                var rates = ratePath.Next(unit, unit);
                interest[path][year] = (double)rates.InterestRate;
                inflation[path][year] = (double)rates.InflationRate;
            }
        }

        return (interest, inflation);
    }

    private static double Correlation(IEnumerable<double> first, IEnumerable<double> second)
    {
        var pairs = first.Zip(second).ToArray();
        var meanFirst = pairs.Average(pair => pair.First);
        var meanSecond = pairs.Average(pair => pair.Second);
        var covariance = pairs.Sum(pair => (pair.First - meanFirst) * (pair.Second - meanSecond));
        var varianceFirst = pairs.Sum(pair => Math.Pow(pair.First - meanFirst, 2));
        var varianceSecond = pairs.Sum(pair => Math.Pow(pair.Second - meanSecond, 2));
        return covariance / Math.Sqrt(varianceFirst * varianceSecond);
    }
}
