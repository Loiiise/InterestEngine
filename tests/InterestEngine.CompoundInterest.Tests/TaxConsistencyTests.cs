namespace InterestEngine.CompoundInterest.Tests;

// A taxed calculation stays consistent: its batch and step-by-step results are equal, its totals add up, and every
// scenario and random run is taxed on its own.
public class TaxConsistencyTests
{
    public static TheoryData<Period, ContributionTiming> PeriodsAndTimings =>
        Grid.Of(Enum.GetValues<Period>(), Enum.GetValues<ContributionTiming>());

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(Period period, ContributionTiming timing)
    {
        var calculator = Mixed(period, timing);
        var periods = 15 * period.PeriodsPerYear();

        calculator.CalculateFinal(1_000m, periods).ShouldBe(calculator.CalculatePeriods(1_000m, periods)[^1]);
    }

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(Period period, ContributionTiming timing)
    {
        var calculator = Mixed(period, timing);
        var periods = 15 * period.PeriodsPerYear();
        var simulation = calculator.StartSimulation(1_000m);

        for (var step = 0; step < periods; step++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(1_000m, periods));
    }

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void The_total_tax_is_the_sum_of_the_taxes(Period period, ContributionTiming timing)
    {
        var results = Mixed(period, timing).CalculatePeriods(1_000m, 15 * period.PeriodsPerYear());

        results[^1].TotalTax.Nominal.ShouldBeApproximately(results.Sum(result => result.Tax.Nominal));
        results[^1].TotalTax.Real.ShouldBeApproximately(results.Sum(result => result.Tax.Real));
        results[^1].TotalTax.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public void Each_scenario_pays_its_own_tax()
    {
        var result = Scenarios(Rate.Range(0m, 0.1m), new StubRandomSource(0.25m), runs: 1).CalculateFinal(1_000m, 1);

        result.Minimum.Tax.Nominal.ShouldBe(0m);
        result.Maximum.Tax.Nominal.ShouldBe(30m);
        result.Average.Tax.Nominal.ShouldBe(15m);
        result.Random.Tax.Nominal.ShouldBe(7.5m);
    }

    [Fact]
    public void Every_random_run_pays_its_own_tax()
    {
        // Only the interest is a range, so every run draws once a year: 2 % and 6 % in the first year.
        var result = Scenarios(Rate.Range(0m, 0.1m), new StubRandomSource(0.2m, 0.6m), runs: 2).CalculateFinal(1_000m, 1);

        result.RandomRuns[0].Tax.Nominal.ShouldBe(6m);
        result.RandomRuns[1].Tax.Nominal.ShouldBe(18m);
    }

    [Fact]
    public void A_scenario_is_taxed_like_a_calculator_with_its_rates()
    {
        var options = Calculators.Options(0m, contribution: -40m, timing: ContributionTiming.End)
            .TaxedWith(Taxes.Wealth(0.002m), Taxes.RealizedGain(0.25m, allowance: 5m));
        var scenarios = new ScenarioCompoundInterestCalculator(
            options with { AnnualInterestRate = Rate.Range(0.01m, 0.08m), AnnualInflationRate = Rate.Range(0m, 0.04m) },
            new StubRandomSource(0.5m),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });

        // The minimum scenario has the lowest return and the highest inflation.
        var minimum = new CompoundInterestCalculator(options with
        {
            AnnualInterestRate = Rate.Fixed(0.01m),
            AnnualInflationRate = Rate.Fixed(0.04m),
        });

        scenarios.CalculatePeriods(1_000m, 10).Select(result => result.Minimum)
            .ShouldBe(minimum.CalculatePeriods(1_000m, 10));
    }

    /// <summary>
    /// A pot that pays a small wealth tax throughout, a tax on its return until 2030 and a tax on realized gains from
    /// 2031, with a rising withdrawal, interest and inflation.
    /// </summary>
    private static CompoundInterestCalculator Mixed(Period period, ContributionTiming timing) =>
        new(Calculators.Options(
                0.05m,
                period,
                contribution: -30m / period.PeriodsPerYear(),
                timing: timing,
                annualContributionIncrease: 0.01m,
                annualInflationRate: 0.02m)
            .TaxedWith(
                Taxes.Wealth(0.002m),
                Taxes.ActualReturn(0.3m, allowance: 5m, carryForwardLosses: true, lossThreshold: 1m) with { UntilYear = 2030 },
                Taxes.RealizedGain(0.25m, allowance: 2m, carryForwardLosses: true) with { FromYear = 2031 }));

    /// <summary>A yearly scenario calculator with a tax of 30 % on the return.</summary>
    private static ScenarioCompoundInterestCalculator Scenarios(Rate annualInterestRate, IRandomSource randomSource, int runs) =>
        new(
            Calculators.Options(0m).TaxedWith(Taxes.ActualReturn(0.3m)) with { AnnualInterestRate = annualInterestRate },
            randomSource,
            new RandomScenarioOptions { Runs = runs, Movement = RateMovement.Independent });
}
