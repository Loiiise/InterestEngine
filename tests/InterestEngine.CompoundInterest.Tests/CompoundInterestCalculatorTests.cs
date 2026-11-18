namespace InterestEngine.CompoundInterest.Tests;

public class CompoundInterestCalculatorTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    public static TheoryData<decimal> IncreasesOfMinus100PercentOrLower => [-1m, -1.5m];

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new CompoundInterestCalculator(null!));

    [Fact]
    public void Rejects_an_undefined_period() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new CompoundInterestCalculator(Calculators.Options(0.05m) with { Period = (Period)42 }));

    [Fact]
    public void Rejects_an_undefined_interest_rate_convention() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m) with { InterestRateConvention = (AnnualRateConvention)42 }));

    [Fact]
    public void Rejects_an_undefined_contribution_timing() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m) with { ContributionTiming = (ContributionTiming)42 }));

    [Theory]
    [MemberData(nameof(IncreasesOfMinus100PercentOrLower))]
    public void Rejects_an_annual_contribution_increase_of_minus_100_percent_or_lower(decimal increase) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m, contribution: 100m) with { AnnualContributionIncrease = increase }));

    [Fact]
    public void Rejects_a_ranged_interest_rate_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m) with { AnnualInterestRate = Rate.Range(0.01m, 0.02m) }));

    [Fact]
    public void Rejects_a_ranged_inflation_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m) with { AnnualInflationRate = Rate.Range(0.01m, 0.02m) }));

    [Fact]
    public void Accepts_ranges_with_a_rate_selector() =>
        Should.NotThrow(() => new CompoundInterestCalculator(
            Calculators.Options(0.05m) with
            {
                AnnualInterestRate = Rate.Range(0.01m, 0.02m),
                AnnualInflationRate = Rate.Range(0m, 0.03m),
            },
            new ScenarioRateSelector(Scenario.Average)));

    [Fact]
    public void Next_rejects_a_ranged_interest_rate_without_a_rate_selector()
    {
        var simulation = Calculators.Calculator(0.05m).StartSimulation(1_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InterestRate = Rate.Range(0.01m, 0.02m) }));
    }

    [Theory]
    [MemberData(nameof(Periods))]
    public void Period_comes_from_the_options(Period period) =>
        Calculators.Calculator(0.05m, period).Period.ShouldBe(period);

    [Fact]
    public void Keeps_its_options()
    {
        var options = Calculators.Options(0.05m, contribution: 100m);

        new CompoundInterestCalculator(options).Options.ShouldBeSameAs(options);
    }

    [Fact]
    public void A_rate_selector_lets_the_calculator_follow_one_scenario_through_ranges()
    {
        var calculator = new CompoundInterestCalculator(
            Calculators.Options(0.05m) with
            {
                AnnualInterestRate = Rate.Range(0.02m, 0.06m),
                AnnualInflationRate = Rate.Range(0.01m, 0.03m),
            },
            new ScenarioRateSelector(Scenario.Minimum));

        var result = calculator.CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.02m);
        result.InflationRate.ShouldBe(0.03m);
        result.ClosingBalance.ShouldBe(new Amount(1_020m, 1_020m / 1.03m));
    }
}
