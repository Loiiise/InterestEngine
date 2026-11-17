namespace InterestEngine.Core.Tests;

// The random scenario always runs once, on a StubRandomSource, so every expectation is deterministic. MonteCarloTests
// covers more runs.
public class ScenarioInterestEngineTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    public static TheoryData<int> PeriodCountsBelowOne => [0, -1, int.MinValue];

    public static TheoryData<decimal, decimal, decimal, int> FixedRuns => Grid.Of(
        [1_000m, -500m],
        [0m, 0.04m],
        [0m, 0.02m],
        [1, 25]);

    public static TheoryData<decimal, decimal, decimal, decimal, decimal, decimal, int> OrderingRuns
    {
        get
        {
            var data = new TheoryData<decimal, decimal, decimal, decimal, decimal, decimal, int>();
            foreach (var amount in new[] { 1m, 1_000m })
            foreach (var (interestMinimum, interestMaximum) in new[] { (0m, 0.05m), (-0.02m, 0.08m), (0.01m, 0.0101m) })
            foreach (var (inflationMinimum, inflationMaximum) in new[] { (0m, 0.03m), (0.02m, 0.02m), (-0.01m, 0.06m) })
            foreach (var deposit in new[] { 0m, 100m })
            foreach (var periods in new[] { 1, 12, 40 })
            {
                data.Add(amount, interestMinimum, interestMaximum, inflationMinimum, inflationMaximum, deposit, periods);
            }

            return data;
        }
    }

    [Fact]
    public void Requires_an_engine_factory() =>
        Should.Throw<ArgumentNullException>(() => new ScenarioInterestEngine<PeriodResult>(null!));

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new ScenarioInterestEngine(null!));

    [Theory]
    [MemberData(nameof(Periods))]
    public void Period_comes_from_the_options(Period period) =>
        new ScenarioInterestEngine(new InterestEngineOptions { Period = period, InterestRate = Rate.Range(0.01m, 0.02m) })
            .Period.ShouldBe(period);

    [Fact]
    public void Creates_one_engine_per_scenario_with_that_scenarios_rate_selector()
    {
        var options = Engines.Options(0.05m);
        var selectors = new List<IRateSelector>();

        _ = new ScenarioInterestEngine<PeriodResult>(selector =>
        {
            selectors.Add(selector);
            return new StandardInterestEngine(options, selector);
        });

        selectors.Count.ShouldBe(4);
        selectors.Select(selector => selector.ShouldBeOfType<ScenarioRateSelector>().Scenario)
            .ShouldBe(Enum.GetValues<Scenario>(), ignoreOrder: true);
    }

    [Fact]
    public void Each_scenario_picks_its_own_rates()
    {
        var result = Engines.Scenarios(Rate.Range(0.03m, 0.07m), Rate.Range(0.01m, 0.04m), randomFraction: 0.25m)
            .CalculateFinal(1_000m, 1);

        AssertRates(result.Minimum, interestRate: 0.03m, inflationRate: 0.04m);
        result.Minimum.ClosingBalance.ShouldBe(new Amount(1_030m, 1_030m / 1.04m));
        AssertRates(result.Maximum, interestRate: 0.07m, inflationRate: 0.01m);
        result.Maximum.ClosingBalance.ShouldBe(new Amount(1_070m, 1_070m / 1.01m));
        AssertRates(result.Average, interestRate: 0.05m, inflationRate: 0.025m);
        result.Average.ClosingBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.025m));
        AssertRates(result.Random, interestRate: 0.04m, inflationRate: 0.0175m);
        result.Random.ClosingBalance.ShouldBe(new Amount(1_040m, 1_040m / 1.0175m));
    }

    [Fact]
    public void Minimum_and_maximum_keep_their_extremes_every_period()
    {
        var result = Engines.Scenarios(Rate.Range(0.03m, 0.07m), Rate.Range(0.01m, 0.04m)).CalculateFinal(1_000m, 10);

        result.Minimum.ClosingBalance.Nominal.ShouldBeApproximately(Oracle.Compound(1_000m, 0.03m, 10));
        result.Minimum.PriceIndex.ShouldBeApproximately(Oracle.PriceIndex(0.04m, 10));
        result.Maximum.ClosingBalance.Nominal.ShouldBeApproximately(Oracle.Compound(1_000m, 0.07m, 10));
        result.Maximum.PriceIndex.ShouldBeApproximately(Oracle.PriceIndex(0.01m, 10));
    }

    [Fact]
    public void Average_follows_the_midpoint_rate_which_is_not_the_mean_of_minimum_and_maximum()
    {
        var result = Engines.Scenarios(Rate.Range(0m, 0.1m)).CalculateFinal(1_000m, 2);

        result.Minimum.ClosingBalance.Nominal.ShouldBe(1_000m);
        result.Maximum.ClosingBalance.Nominal.ShouldBe(1_210m);
        result.Average.ClosingBalance.Nominal.ShouldBe(1_102.5m);
        result.Average.ClosingBalance.Nominal.ShouldNotBe((1_000m + 1_210m) / 2);
    }

    [Fact]
    public void Random_with_a_fraction_of_one_half_equals_average()
    {
        var results = Engines.Scenarios(Rate.Range(0.013m, 0.087m), Rate.Range(-0.01m, 0.045m), randomFraction: 0.5m)
            .CalculatePeriods(1_000m, 12);

        foreach (var result in results)
        {
            result.Random.ShouldBe(result.Average);
        }
    }

    [Fact]
    public void Random_picks_a_new_value_every_period()
    {
        // Two draws per period (interest and inflation), given in pairs so their order doesn't matter.
        var engine = new ScenarioInterestEngine(
            new InterestEngineOptions
            {
                Period = Period.Year,
                InterestRate = Rate.Range(0m, 0.1m),
                InflationRate = Rate.Range(0m, 0.04m),
            },
            new StubRandomSource(0m, 0m, 0.5m, 0.5m, 0.25m, 0.25m),
            Engines.SingleRun);

        var results = engine.CalculatePeriods(1_000m, 3);

        results.Select(r => r.Random.InterestRate).ShouldBe([0m, 0.05m, 0.025m]);
        results.Select(r => r.Random.InflationRate).ShouldBe([0m, 0.02m, 0.01m]);
    }

    [Theory]
    [MemberData(nameof(FixedRuns))]
    public void Fixed_rates_give_four_identical_scenarios(decimal amount, decimal rate, decimal inflation, int periods)
    {
        var engine = new ScenarioInterestEngine(
            Engines.Options(rate, inflation),
            new StubRandomSource(0.6m),
            Engines.SingleRun);

        foreach (var result in engine.CalculatePeriods(amount, periods))
        {
            result.Maximum.ShouldBe(result.Minimum);
            result.Average.ShouldBe(result.Minimum);
            result.Random.ShouldBe(result.Minimum);
        }
    }

    [Theory]
    [MemberData(nameof(OrderingRuns))]
    public void Minimum_average_and_maximum_are_ordered_for_a_positive_balance(
        decimal amount,
        decimal interestMinimum,
        decimal interestMaximum,
        decimal inflationMinimum,
        decimal inflationMaximum,
        decimal deposit,
        int periods)
    {
        var engine = Engines.Scenarios(
            Rate.Range(interestMinimum, interestMaximum),
            Rate.Range(inflationMinimum, inflationMaximum));
        var inputs = Enumerable.Repeat(new PeriodInput { AdjustmentAtStart = deposit }, periods).ToArray();

        foreach (var result in engine.CalculatePeriods(amount, inputs))
        {
            result.Minimum.ClosingBalance.Nominal.ShouldBeLessThanOrEqualTo(result.Average.ClosingBalance.Nominal);
            result.Average.ClosingBalance.Nominal.ShouldBeLessThanOrEqualTo(result.Maximum.ClosingBalance.Nominal);
            result.Minimum.ClosingBalance.Real.ShouldBeLessThanOrEqualTo(result.Average.ClosingBalance.Real);
            result.Average.ClosingBalance.Real.ShouldBeLessThanOrEqualTo(result.Maximum.ClosingBalance.Real);
        }
    }

    [Fact]
    public void Adjust_applies_to_every_scenario()
    {
        var simulation = Engines.Scenarios(Rate.Range(0m, 0.1m)).StartSimulation(1_000m);
        simulation.Next();

        simulation.Adjust(100m);
        var result = simulation.Next();

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Adjustment.Nominal.ShouldBe(100m);
        }

        result.Minimum.ClosingBalance.Nominal.ShouldBe(1_100m);
        result.Average.ClosingBalance.Nominal.ShouldBe(1_207.5m);
        result.Maximum.ClosingBalance.Nominal.ShouldBe(1_320m);
        result.Random.ClosingBalance.Nominal.ShouldBe(1_153.125m);
    }

    [Fact]
    public void A_period_input_applies_to_every_scenario()
    {
        var result = Engines.Scenarios(Rate.Range(0m, 0.1m)).StartSimulation(1_000m)
            .Next(new PeriodInput { AdjustmentAtEnd = -50m });

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Adjustment.Nominal.ShouldBe(-50m);
        }

        result.Minimum.ClosingBalance.Nominal.ShouldBe(950m);
        result.Maximum.ClosingBalance.Nominal.ShouldBe(1_050m);
    }

    [Fact]
    public void A_ranged_inflation_for_one_period_only_changes_the_real_values()
    {
        var result = Engines.Scenarios(Rate.Fixed(0.05m)).StartSimulation(1_000m)
            .Next(new PeriodInput { InflationRate = Rate.Range(0.01m, 0.03m) });

        result.Minimum.ClosingBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.03m));
        result.Maximum.ClosingBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.01m));
        result.Average.ClosingBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.02m));
        result.Random.ClosingBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.015m));
    }

    [Fact]
    public void A_ranged_interest_rate_for_one_period_only_spreads_that_period()
    {
        var results = Engines.Scenarios(Rate.Fixed(0.04m)).CalculatePeriods(1_000m,
        [
            new PeriodInput(),
            new PeriodInput { InterestRate = Rate.Range(0.02m, 0.06m) },
        ]);

        results[0].Maximum.ShouldBe(results[0].Minimum);
        results[1].Minimum.InterestRate.ShouldBe(0.02m);
        results[1].Average.InterestRate.ShouldBe(0.04m);
        results[1].Maximum.InterestRate.ShouldBe(0.06m);
        results[1].Minimum.ClosingBalance.Nominal.ShouldBe(1_060.8m);
        results[1].Maximum.ClosingBalance.Nominal.ShouldBe(1_102.4m);
    }

    [Fact]
    public void Every_period_has_four_results_with_the_same_period_number()
    {
        var results = Engines.Scenarios(Rate.Range(0.01m, 0.05m)).CalculatePeriods(1_000m, 5);

        results.Count.ShouldBe(5);
        for (var index = 0; index < results.Count; index++)
        {
            foreach (var scenario in Enum.GetValues<Scenario>())
            {
                results[index][scenario].PeriodNumber.ShouldBe(index + 1);
            }
        }
    }

    [Fact]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods()
    {
        var engine = Engines.Scenarios(Rate.Range(0.01m, 0.05m), Rate.Range(0m, 0.02m));

        engine.CalculateFinal(1_000m, 8).ShouldBe(engine.CalculatePeriods(1_000m, 8)[^1]);
    }

    [Fact]
    public void A_step_by_step_simulation_equals_CalculatePeriods()
    {
        var engine = Engines.Scenarios(Rate.Range(0.01m, 0.05m), Rate.Range(0m, 0.02m));
        var simulation = engine.StartSimulation(1_000m);

        for (var period = 0; period < 6; period++)
        {
            simulation.Next();
        }

        simulation.PeriodsCompleted.ShouldBe(6);
        simulation.Results.ShouldBe(engine.CalculatePeriods(1_000m, 6));
    }

    [Theory]
    [MemberData(nameof(PeriodCountsBelowOne))]
    public void CalculateFinal_rejects_fewer_than_one_period(int periods) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            Engines.Scenarios(Rate.Range(0.01m, 0.02m)).CalculateFinal(1_000m, periods));

    [Theory]
    [MemberData(nameof(PeriodCountsBelowOne))]
    public void CalculatePeriods_rejects_fewer_than_one_period(int periods) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            Engines.Scenarios(Rate.Range(0.01m, 0.02m)).CalculatePeriods(1_000m, periods));

    [Fact]
    public void Calculating_requires_inputs() =>
        Should.Throw<ArgumentNullException>(() =>
            Engines.Scenarios(Rate.Range(0.01m, 0.02m)).CalculatePeriods(1_000m, (IReadOnlyList<PeriodInput>)null!));

    [Fact]
    public void Calculating_rejects_an_empty_list_of_inputs() =>
        Should.Throw<ArgumentException>(() =>
            Engines.Scenarios(Rate.Range(0.01m, 0.02m)).CalculateFinal(1_000m, Array.Empty<PeriodInput>()));

    [Fact]
    public void A_specialised_engine_schedules_its_own_payments_in_every_scenario()
    {
        var options = new InterestEngineOptions { Period = Period.Year, InterestRate = Rate.Range(0.02m, 0.06m) };
        var engine = new ScenarioInterestEngine<PeriodResult>(
            selector => new InterestOnlyLoanEngine(options, selector),
            new StubRandomSource(0.5m),
            Engines.SingleRun);

        var results = engine.CalculatePeriods(1_000m, 5);

        foreach (var result in results)
        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].ClosingBalance.Nominal.ShouldBe(1_000m);
        }

        var final = results[^1];
        final.Minimum.TotalInterest.Nominal.ShouldBe(100m);
        final.Average.TotalInterest.Nominal.ShouldBe(200m);
        final.Maximum.TotalInterest.Nominal.ShouldBe(300m);
        final.Random.TotalInterest.Nominal.ShouldBe(200m);
        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            final[scenario].TotalAdjustments.Nominal.ShouldBe(-final[scenario].TotalInterest.Nominal);
        }
    }

    [Fact]
    public void Each_scenarios_engine_is_told_its_own_rates()
    {
        var options = new InterestEngineOptions
        {
            Period = Period.Year,
            InterestRate = Rate.Range(0.02m, 0.06m),
            InflationRate = Rate.Range(0.01m, 0.03m),
        };
        var engines = new Dictionary<Scenario, ContributionEngine>();
        var engine = new ScenarioInterestEngine<ContributionPeriodResult>(
            selector =>
            {
                var contributionEngine = new ContributionEngine(options, contribution: 0m, selector);
                engines[selector.ShouldBeOfType<ScenarioRateSelector>().Scenario] = contributionEngine;
                return contributionEngine;
            },
            new StubRandomSource(0.25m),
            Engines.SingleRun);

        engine.CalculateFinal(1_000m, 1);

        AssertContext(engines[Scenario.Minimum].Contexts.Single(), interestRate: 0.02m, inflationRate: 0.03m);
        AssertContext(engines[Scenario.Maximum].Contexts.Single(), interestRate: 0.06m, inflationRate: 0.01m);
        AssertContext(engines[Scenario.Average].Contexts.Single(), interestRate: 0.04m, inflationRate: 0.02m);
        AssertContext(engines[Scenario.Random].Contexts.Single(), interestRate: 0.03m, inflationRate: 0.015m);
    }

    private static void AssertRates(PeriodResult result, decimal interestRate, decimal inflationRate)
    {
        result.InterestRate.ShouldBe(interestRate);
        result.InflationRate.ShouldBe(inflationRate);
    }

    private static void AssertContext(PeriodContext context, decimal interestRate, decimal inflationRate)
    {
        context.InterestRate.ShouldBe(interestRate);
        context.InflationRate.ShouldBe(inflationRate);
    }
}
