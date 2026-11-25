namespace InterestEngine.Core.Tests;

// How a ScenarioInterestEngine calculates the random scenario more than once. Every test sets a small number of runs,
// except the ones about the default and the mean of many runs.
public class MonteCarloTests
{
    public static TheoryData<int> RunCountsBelowOne => [0, -1, int.MinValue];

    public static TheoryData<int> RunCounts => [1, 2, 7];

    public static TheoryData<decimal> Percentiles => [0m, 10m, 50m, 90m, 100m];

    // Independent, and the default movement.
    public static TheoryData<decimal, decimal> Movements => new() { { 0m, 0m }, { 0.7m, 0.8m } };

    public static TheoryData<decimal, decimal, decimal, decimal, decimal, decimal, int> BoundedRuns
    {
        get
        {
            var data = new TheoryData<decimal, decimal, decimal, decimal, decimal, decimal, int>();
            foreach (var amount in new[] { 1m, 1_000m })
            foreach (var (interestMinimum, interestMaximum) in new[] { (0m, 0.05m), (-0.02m, 0.08m) })
            foreach (var (inflationMinimum, inflationMaximum) in new[] { (0m, 0.03m), (-0.01m, 0.06m) })
            foreach (var deposit in new[] { 0m, 100m })
            foreach (var periods in new[] { 12, 40 })
            {
                data.Add(amount, interestMinimum, interestMaximum, inflationMinimum, inflationMaximum, deposit, periods);
            }

            return data;
        }
    }

    [Fact]
    public void Options_default_to_1000_runs()
    {
        RandomScenarioOptions.DefaultRuns.ShouldBe(1_000);
        new RandomScenarioOptions().Runs.ShouldBe(1_000);
    }

    [Fact]
    public void Without_options_the_engine_calculates_1000_runs() =>
        // A single period keeps the default quick.
        new ScenarioInterestEngine(RangedOptions(), new StubRandomSource(0.5m))
            .CalculateFinal(1_000m, 1)
            .RandomRuns.Count.ShouldBe(1_000);

    [Theory]
    [MemberData(nameof(RunCountsBelowOne))]
    public void Rejects_fewer_than_one_run(int runs)
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new ScenarioInterestEngine(RangedOptions(), randomOptions: Engines.Runs(runs)));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new ScenarioInterestEngine<PeriodResult>(
                selector => new StandardInterestEngine(RangedOptions(), selector),
                randomOptions: Engines.Runs(runs)));
    }

    [Theory]
    [MemberData(nameof(RunCounts))]
    public void Every_period_has_one_result_per_run(int runs)
    {
        var results = new ScenarioInterestEngine(RangedOptions(), new StubRandomSource(0.3m), Engines.Runs(runs))
            .CalculatePeriods(1_000m, 4);

        results.Count.ShouldBe(4);
        for (var index = 0; index < results.Count; index++)
        {
            results[index].RandomRuns.Count.ShouldBe(runs);
            results[index].RandomRuns.Select(run => run.PeriodNumber).ShouldAllBe(number => number == index + 1);
        }
    }

    [Theory]
    [MemberData(nameof(RunCounts))]
    public void The_engine_factory_is_called_once_per_scenario_whatever_the_number_of_runs(int runs)
    {
        var calls = 0;

        _ = new ScenarioInterestEngine<PeriodResult>(
            selector =>
            {
                calls++;
                return new StandardInterestEngine(RangedOptions(), selector);
            },
            randomOptions: Engines.Runs(runs));

        calls.ShouldBe(4);
    }

    [Fact]
    public void Each_run_is_a_simulation_of_the_random_scenarios_engine_stepped_in_lock_step()
    {
        // A ContributionEngine records the context of every period it calculates, in whichever simulation.
        var engines = new Dictionary<Scenario, ContributionEngine>();
        var engine = new ScenarioInterestEngine<ContributionPeriodResult>(
            selector =>
            {
                var contributionEngine = new ContributionEngine(RangedOptions(), contribution: 0m, selector);
                engines[selector.ShouldBeOfType<ScenarioRateSelector>().Scenario] = contributionEngine;
                return contributionEngine;
            },
            new StubRandomSource(0.5m),
            Engines.Runs(3));

        engine.CalculatePeriods(1_000m, 2);

        engines[Scenario.Minimum].Contexts.Select(context => context.PeriodNumber).ShouldBe([1, 2]);
        engines[Scenario.Maximum].Contexts.Select(context => context.PeriodNumber).ShouldBe([1, 2]);
        engines[Scenario.Average].Contexts.Select(context => context.PeriodNumber).ShouldBe([1, 2]);
        engines[Scenario.Random].Contexts.Select(context => context.PeriodNumber).ShouldBe([1, 1, 1, 2, 2, 2]);
    }

    [Fact]
    public void Runs_that_share_a_source_take_turns_drawing_their_rates()
    {
        // A stub source splits into itself, so the runs share its fractions. Stepped together, every period each run
        // draws its interest and then its inflation, run after run. The draws come in pairs, so the order within a run
        // doesn't matter. A real source gives every run numbers of its own (see the tests on seeds below).
        var engine = new ScenarioInterestEngine(
            new InterestEngineOptions
            {
                Period = Period.Year,
                InterestRate = Rate.Range(0m, 0.1m),
                InflationRate = Rate.Range(0m, 0.04m),
            },
            new StubRandomSource(0m, 0m, 0.5m, 0.5m, 0.25m, 0.25m, 0.75m, 0.75m, 0.1m, 0.1m, 0.9m, 0.9m),
            Engines.Runs(3));

        var results = engine.CalculatePeriods(1_000m, 2);

        results[0].RandomRuns.Select(run => run.InterestRate).ShouldBe([0m, 0.05m, 0.025m]);
        results[0].RandomRuns.Select(run => run.InflationRate).ShouldBe([0m, 0.02m, 0.01m]);
        results[1].RandomRuns.Select(run => run.InterestRate).ShouldBe([0.075m, 0.01m, 0.09m]);
        results[1].RandomRuns.Select(run => run.InflationRate).ShouldBe([0.03m, 0.004m, 0.036m]);
        results[0].Random.ShouldBeSameAs(results[0].RandomRuns[0]);
    }

    [Fact]
    public void Each_run_compounds_its_own_rates()
    {
        var results = TwoRunsWithDifferentRates().CalculatePeriods(1_000m, 2);

        var first = results.Select(result => result.RandomRuns[0]).ToArray();
        var second = results.Select(result => result.RandomRuns[1]).ToArray();
        first.Select(result => result.ClosingBalance.Nominal).ShouldBe([1_100m, 1_122m]);
        second.Select(result => result.ClosingBalance.Nominal).ShouldBe([1_020m, 1_040.4m]);
        first[1].OpeningBalance.Nominal.ShouldBe(1_100m);
        second[1].OpeningBalance.Nominal.ShouldBe(1_020m);
        first[1].TotalInterest.Nominal.ShouldBe(122m);
        second[1].TotalInterest.Nominal.ShouldBe(40.4m);
    }

    [Fact]
    public void Adjust_applies_to_every_run()
    {
        var simulation = TwoRunsWithDifferentRates().StartSimulation(1_000m);
        simulation.Next();

        simulation.Adjust(100m);
        var result = simulation.Next();

        result.RandomRuns.Select(run => run.Adjustment.Nominal).ShouldBe([100m, 100m]);
        result.RandomRuns.Select(run => run.ClosingBalance.Nominal).ShouldBe([1_224m, 1_142.4m]);
    }

    [Fact]
    public void A_period_input_applies_to_every_run()
    {
        var result = TwoRunsWithDifferentRates().StartSimulation(1_000m)
            .Next(new PeriodInput { AdjustmentAtEnd = -50m });

        result.RandomRuns.Select(run => run.Adjustment.Nominal).ShouldBe([-50m, -50m]);
        result.RandomRuns.Select(run => run.ClosingBalance.Nominal).ShouldBe([1_050m, 970m]);
    }

    [Fact]
    public void Every_run_draws_its_own_value_from_a_range_in_a_period_input()
    {
        var engine = new ScenarioInterestEngine(
            Engines.Options(0.04m),
            new StubRandomSource(0.5m, 0.1m),
            Engines.Runs(2));

        var result = engine.StartSimulation(1_000m).Next(new PeriodInput { InterestRate = Rate.Range(0m, 0.2m) });

        result.RandomRuns.Select(run => run.InterestRate).ShouldBe([0.1m, 0.02m]);
    }

    [Fact]
    public void Runs_draw_different_rates()
    {
        var result = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 5), Engines.Runs(5))
            .CalculateFinal(1_000m, 1);

        result.RandomRuns.Select(run => run.InterestRate).Distinct().Count().ShouldBe(5);
        result.RandomRuns.Select(run => run.InflationRate).Distinct().Count().ShouldBe(5);
    }

    [Theory]
    [MemberData(nameof(Movements))]
    public void Every_run_draws_exactly_like_a_calculation_of_one_engine_following_the_random_scenario(
        decimal correlation,
        decimal persistence)
    {
        // Each calculation of one engine splits off the next source, and so does each run, in run order. With one run,
        // this is what the random scenario was before it had runs.
        var options = RangedOptions();
        var movement = new RateMovement { Correlation = correlation, Persistence = persistence };
        var single = new StandardInterestEngine(
            options,
            new ScenarioRateSelector(Scenario.Random, new SystemRandomSource(seed: 42), movement));
        var scenarios = new ScenarioInterestEngine(
            options,
            new SystemRandomSource(seed: 42),
            new RandomScenarioOptions { Runs = 3, Movement = movement });

        var results = scenarios.CalculatePeriods(1_000m, 24);

        for (var run = 0; run < 3; run++)
        {
            results.Select(result => result.RandomRuns[run]).ShouldBe(single.CalculatePeriods(1_000m, 24));
        }
    }

    [Theory]
    [MemberData(nameof(Movements))]
    public void A_run_is_the_same_whatever_the_number_of_runs(decimal correlation, decimal persistence)
    {
        var movement = new RateMovement { Correlation = correlation, Persistence = persistence };
        var few = new ScenarioInterestEngine(
                RangedOptions(),
                new SystemRandomSource(seed: 42),
                new RandomScenarioOptions { Runs = 2, Movement = movement })
            .CalculatePeriods(1_000m, 6);
        var many = new ScenarioInterestEngine(
                RangedOptions(),
                new SystemRandomSource(seed: 42),
                new RandomScenarioOptions { Runs = 5, Movement = movement })
            .CalculatePeriods(1_000m, 6);

        for (var period = 0; period < 6; period++)
        {
            many[period].RandomRuns.Take(2).ShouldBe(few[period].RandomRuns);
        }
    }

    [Theory]
    [MemberData(nameof(Movements))]
    public void Runs_one_at_a_time_are_the_runs_of_a_whole_calculation(decimal correlation, decimal persistence)
    {
        var options = new RandomScenarioOptions
        {
            Runs = 3,
            Movement = new RateMovement { Correlation = correlation, Persistence = persistence },
        };
        var whole = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 42), options)
            .CalculatePeriods(1_000m, 6);

        var oneAtATime = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 42), options)
            .CalculateRandomRuns(1_000m, 6)
            .ToArray();

        oneAtATime.Length.ShouldBe(3);
        for (var run = 0; run < 3; run++)
        {
            oneAtATime[run].ShouldBe(whole.Select(result => result.RandomRuns[run]));
        }
    }

    [Fact]
    public void Runs_one_at_a_time_take_the_same_inputs_as_a_whole_calculation()
    {
        var inputs = new[]
        {
            new PeriodInput { AdjustmentAtStart = 100m },
            new PeriodInput { InterestRate = Rate.Range(0m, 0.2m) },
            new PeriodInput { AdjustmentAtEnd = -50m },
        };
        var whole = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 7), Engines.Runs(4))
            .CalculatePeriods(1_000m, inputs);

        var oneAtATime = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 7), Engines.Runs(4))
            .CalculateRandomRuns(1_000m, inputs)
            .ToArray();

        oneAtATime.Length.ShouldBe(4);
        for (var run = 0; run < 4; run++)
        {
            oneAtATime[run].ShouldBe(whole.Select(result => result.RandomRuns[run]));
        }
    }

    [Fact]
    public void Runs_one_at_a_time_are_calculated_as_they_are_enumerated()
    {
        // A ContributionEngine records every period it calculates, so the random scenario's engine shows how many runs
        // have been calculated.
        ContributionEngine? random = null;
        var engine = new ScenarioInterestEngine<ContributionPeriodResult>(
            selector =>
            {
                var contributionEngine = new ContributionEngine(RangedOptions(), contribution: 0m, selector);
                if (selector.ShouldBeOfType<ScenarioRateSelector>().Scenario == Scenario.Random)
                {
                    random = contributionEngine;
                }

                return contributionEngine;
            },
            new SystemRandomSource(seed: 42),
            Engines.Runs(3));

        var runs = engine.CalculateRandomRuns(1_000m, 2);
        random.ShouldNotBeNull().Contexts.ShouldBeEmpty();

        _ = runs.First();
        random.Contexts.Count.ShouldBe(2);
    }

    [Fact]
    public void Runs_one_at_a_time_check_their_periods_straight_away()
    {
        var engine = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 42), Engines.Runs(2));

        Should.Throw<ArgumentOutOfRangeException>(() => engine.CalculateRandomRuns(1_000m, 0));
        Should.Throw<ArgumentNullException>(() => engine.CalculateRandomRuns(1_000m, null!));
        Should.Throw<ArgumentException>(() => engine.CalculateRandomRuns(1_000m, []));
    }

    [Theory]
    [MemberData(nameof(Percentiles))]
    public void Every_percentile_of_a_single_run_is_that_runs_value(decimal percentile)
    {
        var result = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 7), Engines.SingleRun)
            .CalculateFinal(1_000m, 10);

        result.RandomRuns.Distribution(run => run.ClosingBalance.Real).Percentile(percentile)
            .ShouldBe(result.Random.ClosingBalance.Real);
    }

    [Fact]
    public void The_same_seed_and_number_of_runs_give_the_same_results()
    {
        var first = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 42), Engines.Runs(5));
        var second = new ScenarioInterestEngine(RangedOptions(), new SystemRandomSource(seed: 42), Engines.Runs(5));

        first.CalculatePeriods(1_000m, 6).ShouldBe(second.CalculatePeriods(1_000m, 6));
    }

    [Theory]
    [MemberData(nameof(BoundedRuns))]
    public void Every_run_stays_between_the_minimum_and_maximum_scenarios_for_a_positive_balance(
        decimal amount,
        decimal interestMinimum,
        decimal interestMaximum,
        decimal inflationMinimum,
        decimal inflationMaximum,
        decimal deposit,
        int periods)
    {
        var engine = new ScenarioInterestEngine(
            new InterestEngineOptions
            {
                Period = Period.Year,
                InterestRate = Rate.Range(interestMinimum, interestMaximum),
                InflationRate = Rate.Range(inflationMinimum, inflationMaximum),
            },
            new SystemRandomSource(seed: 1),
            Engines.Runs(25));
        var inputs = Enumerable.Repeat(new PeriodInput { AdjustmentAtStart = deposit }, periods).ToArray();

        foreach (var result in engine.CalculatePeriods(amount, inputs))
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
    public void The_mean_of_many_runs_approaches_the_average_scenario()
    {
        // With independent draws, which Engines.Runs uses, the expected product of the growth factors is the product of
        // the expected factors: the Average scenario. A run's balance after 10 periods varies by about 9 %, so the mean of 2,000 runs lands
        // within about 0.2 % of it; the 1 % tolerance leaves a wide margin. Seeded, so deterministic.
        var result = new ScenarioInterestEngine(
                new InterestEngineOptions { Period = Period.Year, InterestRate = Rate.Range(0m, 0.1m) },
                new SystemRandomSource(seed: 2026),
                Engines.Runs(2_000))
            .CalculateFinal(1_000m, 10);

        var average = result.Average.ClosingBalance.Nominal;
        result.RandomRuns.Distribution(run => run.ClosingBalance.Nominal).Mean.ShouldBe(average, average * 0.01m);
    }

    private static InterestEngineOptions RangedOptions() => new()
    {
        Period = Period.Year,
        InterestRate = Rate.Range(0.01m, 0.07m),
        InflationRate = Rate.Range(0m, 0.04m),
    };

    /// <summary>
    /// Two runs without inflation: the first earns 10 % in the first period, the second 2 %; after that both earn 2 %.
    /// </summary>
    private static ScenarioInterestEngine TwoRunsWithDifferentRates() =>
        new(
            new InterestEngineOptions { Period = Period.Year, InterestRate = Rate.Range(0m, 0.2m) },
            new StubRandomSource(0.5m, 0.1m),
            Engines.Runs(2));
}
