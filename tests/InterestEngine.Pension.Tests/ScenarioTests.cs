namespace InterestEngine.Pension.Tests;

// The random scenario runs once, on a StubRandomSource, so every expectation is deterministic. Every year the random
// path draws the return first and then the inflation, but only for a rate that is a range.
public class ScenarioTests
{
    public static TheoryData<int, int> OrderingRuns => Grid.Of([0, 10], [1, 10]);

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new ScenarioPensionCalculator(null!));

    [Fact]
    public void Period_is_a_year() =>
        Pensions.Scenarios(RangedOptions()).Period.ShouldBe(Period.Year);

    [Fact]
    public void Each_scenario_picks_its_own_return()
    {
        foreach (var result in Pensions.Scenarios(RangedOptions()).CalculatePeriods(10_000m, 5))
        {
            result.Minimum.InterestRate.ShouldBe(0.02m);
            result.Maximum.InterestRate.ShouldBe(0.1m);
            result.Average.InterestRate.ShouldBe(0.06m);
            result.Random.InterestRate.ShouldBe(0.04m);
        }
    }

    [Fact]
    public void Each_scenario_picks_its_own_inflation()
    {
        foreach (var result in Pensions.Scenarios(RangedOptions()).CalculatePeriods(10_000m, 5))
        {
            result.Minimum.InflationRate.ShouldBe(0.03m);
            result.Maximum.InflationRate.ShouldBe(0.01m);
            result.Average.InflationRate.ShouldBe(0.02m);
            result.Random.InflationRate.ShouldBe(0.015m);
        }
    }

    [Fact]
    public void Each_scenario_pays_out_the_annuity_of_its_own_return()
    {
        var options = RangedOptions() with { AccumulationYears = 0, PayoutYears = 5 };

        var result = Pensions.Scenarios(options).CalculateFinal(10_000m, 1);

        result.Minimum.Payout.Nominal.ShouldBeApproximately(Oracle.AnnuityPayment(10_000m, 0.02m, 5));
        result.Maximum.Payout.Nominal.ShouldBeApproximately(Oracle.AnnuityPayment(10_000m, 0.1m, 5));
        result.Average.Payout.Nominal.ShouldBeApproximately(Oracle.AnnuityPayment(10_000m, 0.06m, 5));
        result.Random.Payout.Nominal.ShouldBeApproximately(Oracle.AnnuityPayment(10_000m, 0.04m, 5));
    }

    [Theory]
    [MemberData(nameof(OrderingRuns))]
    public void The_minimum_yields_the_least_and_the_maximum_the_most(int accumulationYears, int payoutYears)
    {
        var options = new PensionOptions
        {
            AnnualInterestRate = Rate.Range(0.01m, 0.08m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
            AccumulationYears = accumulationYears,
            PayoutYears = payoutYears,
            Contribution = 2_400m,
        };

        foreach (var result in Pensions.Scenarios(options).CalculatePeriods(10_000m, accumulationYears + payoutYears))
        {
            ShouldBeOrdered(result, r => r.ClosingBalance.Nominal);
            ShouldBeOrdered(result, r => r.ClosingBalance.Real);
            ShouldBeOrdered(result, r => r.Payout.Nominal);
            ShouldBeOrdered(result, r => r.Payout.Real);
            ShouldBeOrdered(result, r => r.TotalPayouts.Nominal);
            ShouldBeOrdered(result, r => r.TotalPayouts.Real);
            ShouldBeOrdered(result, r => r.TotalInterest.Nominal);
            ShouldBeOrdered(result, r => r.TotalInterest.Real);
        }
    }

    [Fact]
    public void Random_rates_move_every_year()
    {
        var options = RangedOptions() with
        {
            AnnualInterestRate = Rate.Range(0m, 0.1m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
        };

        // Two draws a year: the return, then the inflation.
        var results = Pensions.Scenarios(options, 0.1m, 0.5m, 0.9m, 0.25m, 0.5m, 0.75m).CalculatePeriods(1_000m, 3);

        results.Select(r => r.Random.InterestRate).ShouldBe([0.01m, 0.09m, 0.05m]);
        results.Select(r => r.Random.InflationRate).ShouldBe([0.02m, 0.01m, 0.03m]);
    }

    [Fact]
    public void Fixed_rates_give_four_identical_scenarios()
    {
        var calculator = new ScenarioPensionCalculator(
            Pensions.Options(
                0.05m,
                accumulationYears: 10,
                payoutYears: 10,
                contribution: 1_000m,
                annualContributionIncrease: 0.02m,
                annualInflationRate: 0.02m),
            new StubRandomSource(0.6m),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });

        foreach (var result in calculator.CalculatePeriods(10_000m, 20))
        {
            result.Maximum.ShouldBe(result.Minimum);
            result.Average.ShouldBe(result.Minimum);
            result.Random.ShouldBe(result.Minimum);
        }
    }

    [Fact]
    public void Calculates_the_random_scenario_once_per_run()
    {
        var calculator = new ScenarioPensionCalculator(
            RangedOptions(),
            new SystemRandomSource(seed: 7),
            new RandomScenarioOptions { Runs = 3 });

        calculator.CalculateFinal(10_000m, 5).RandomRuns.Count.ShouldBe(3);
    }

    [Fact]
    public void Every_random_run_shares_its_rates_over_both_routes()
    {
        var calculator = new ScenarioPensionCalculator(
            RangedOptions(),
            new SystemRandomSource(seed: 11),
            new RandomScenarioOptions { Runs = 5 });

        foreach (var result in calculator.CalculatePeriods(10_000m, 5))
        foreach (var run in result.RandomRuns)
        {
            run.Alternative.InterestRate.ShouldBe(run.InterestRate);
            run.Alternative.InflationRate.ShouldBe(run.InflationRate);
            run.Alternative.PriceIndex.ShouldBe(run.PriceIndex);
        }
    }

    [Fact]
    public void Adjustments_apply_to_every_scenario_and_both_routes()
    {
        var simulation = Pensions.Scenarios(RangedOptions() with { Contribution = 0m }).StartSimulation(1_000m);

        simulation.Adjust(500m);
        var result = simulation.Next();

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Adjustment.Nominal.ShouldBe(500m);
            result[scenario].Alternative.Adjustment.Nominal.ShouldBe(500m);
        }
    }

    private static void ShouldBeOrdered(
        ScenarioResult<PensionPeriodResult> result,
        Func<PensionPeriodResult, decimal> figure)
    {
        figure(result.Minimum).ShouldBeLessThanOrEqualTo(figure(result.Average));
        figure(result.Average).ShouldBeLessThanOrEqualTo(figure(result.Maximum));
    }

    /// <summary>
    /// A return of 2-10 % and 1-3 % inflation a year; three years of saving 1,000 a year, then two years of payouts.
    /// </summary>
    private static PensionOptions RangedOptions() =>
        new()
        {
            AnnualInterestRate = Rate.Range(0.02m, 0.1m),
            AnnualInflationRate = Rate.Range(0.01m, 0.03m),
            AccumulationYears = 3,
            PayoutYears = 2,
            Contribution = 1_000m,
        };
}
