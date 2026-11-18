namespace InterestEngine.CompoundInterest.Tests;

// The random scenario runs once, on a StubRandomSource, so every expectation is deterministic.
public class ScenarioTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    public static TheoryData<decimal, ContributionTiming, int, Period> OrderingRuns => Grid.Of(
        [0m, 100m, -100m],
        Enum.GetValues<ContributionTiming>(),
        [1, 12, 40],
        Enum.GetValues<Period>());

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new ScenarioCompoundInterestCalculator(null!));

    [Theory]
    [MemberData(nameof(Periods))]
    public void Period_comes_from_the_options(Period period) =>
        Calculators.Scenarios(Rate.Range(0.01m, 0.02m), period: period).Period.ShouldBe(period);

    [Fact]
    public void Each_scenario_picks_its_own_annual_rates()
    {
        var result = Calculators.Scenarios(Rate.Range(0.03m, 0.07m), Rate.Range(0.01m, 0.04m))
            .CalculateFinal(1_000m, 1);

        AssertRates(result.Minimum, interestRate: 0.03m, inflationRate: 0.04m);
        AssertRates(result.Maximum, interestRate: 0.07m, inflationRate: 0.01m);
        AssertRates(result.Average, interestRate: 0.05m, inflationRate: 0.025m);
        AssertRates(result.Random, interestRate: 0.04m, inflationRate: 0.0175m);
        result.Average.ClosingBalance.ShouldBe(new Amount(1_050m, 1_050m / 1.025m));
    }

    [Fact]
    public void Each_monthly_scenario_compounds_to_its_annual_rate()
    {
        var result = Calculators.Scenarios(Rate.Range(0.02m, 0.06m), period: Period.Month).CalculateFinal(1_000m, 12);

        result.Minimum.ClosingBalance.Nominal.ShouldBeApproximately(1_020m);
        result.Maximum.ClosingBalance.Nominal.ShouldBeApproximately(1_060m);
        result.Average.ClosingBalance.Nominal.ShouldBeApproximately(1_040m);
        result.Random.ClosingBalance.Nominal.ShouldBeApproximately(1_030m);
    }

    [Fact]
    public void Every_scenario_makes_the_contribution()
    {
        var result = Calculators.Scenarios(Rate.Range(0m, 0.1m), contribution: 100m).CalculateFinal(1_000m, 1);

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Contribution.Nominal.ShouldBe(100m);
        }

        result.Minimum.ClosingBalance.Nominal.ShouldBe(1_100m);
        result.Average.ClosingBalance.Nominal.ShouldBe(1_155m);
        result.Maximum.ClosingBalance.Nominal.ShouldBe(1_210m);
        result.Random.ClosingBalance.Nominal.ShouldBe(1_127.5m);
    }

    [Fact]
    public void Each_scenario_stops_withdrawals_at_its_own_balance()
    {
        var results = Calculators.Scenarios(Rate.Range(0m, 0.1m), contribution: -600m, timing: ContributionTiming.End)
            .CalculatePeriods(1_000m, 2);

        results[0].Minimum.ClosingBalance.Nominal.ShouldBe(400m);
        results[0].Average.ClosingBalance.Nominal.ShouldBe(450m);
        results[0].Maximum.ClosingBalance.Nominal.ShouldBe(500m);
        results[0].Random.ClosingBalance.Nominal.ShouldBe(425m);

        var final = results[1];
        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            final[scenario].ClosingBalance.Nominal.ShouldBe(0m);
        }

        final.Minimum.Shortfall.Nominal.ShouldBe(200m);
        final.Average.Shortfall.Nominal.ShouldBe(127.5m);
        final.Maximum.Shortfall.Nominal.ShouldBe(50m);
        final.Random.Shortfall.Nominal.ShouldBe(164.375m);
    }

    [Theory]
    [MemberData(nameof(OrderingRuns))]
    public void Minimum_average_and_maximum_are_ordered(
        decimal contribution,
        ContributionTiming timing,
        int periods,
        Period period)
    {
        var calculator = Calculators.Scenarios(
            Rate.Range(-0.01m, 0.08m),
            Rate.Range(0m, 0.04m),
            period,
            contribution,
            timing);

        foreach (var result in calculator.CalculatePeriods(1_000m, periods))
        {
            result.Minimum.ClosingBalance.Nominal.ShouldBeLessThanOrEqualTo(result.Average.ClosingBalance.Nominal);
            result.Average.ClosingBalance.Nominal.ShouldBeLessThanOrEqualTo(result.Maximum.ClosingBalance.Nominal);
            result.Minimum.ClosingBalance.Real.ShouldBeLessThanOrEqualTo(result.Average.ClosingBalance.Real);
            result.Average.ClosingBalance.Real.ShouldBeLessThanOrEqualTo(result.Maximum.ClosingBalance.Real);
        }
    }

    [Fact]
    public void Fixed_rates_give_four_identical_scenarios()
    {
        var calculator = new ScenarioCompoundInterestCalculator(
            Calculators.Options(0.04m, Period.Month, contribution: -150m, annualInflationRate: 0.02m),
            new StubRandomSource(0.6m),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });

        foreach (var result in calculator.CalculatePeriods(5_000m, 48))
        {
            result.Maximum.ShouldBe(result.Minimum);
            result.Average.ShouldBe(result.Minimum);
            result.Random.ShouldBe(result.Minimum);
        }
    }

    [Fact]
    public void Calculates_the_random_scenario_once_per_run()
    {
        var calculator = new ScenarioCompoundInterestCalculator(
            new CompoundInterestOptions { Period = Period.Year, AnnualInterestRate = Rate.Range(0m, 0.1m) },
            new SystemRandomSource(seed: 7),
            new RandomScenarioOptions { Runs = 3 });

        calculator.CalculateFinal(1_000m, 5).RandomRuns.Count.ShouldBe(3);
    }

    private static void AssertRates(PeriodResult result, decimal interestRate, decimal inflationRate)
    {
        result.InterestRate.ShouldBe(interestRate);
        result.InflationRate.ShouldBe(inflationRate);
    }
}
