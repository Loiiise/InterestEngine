namespace InterestEngine.Pension.Tests;

// Checking the options and the starting amount, and the basics every calculation shares: yearly periods with annual
// rates.
public class PensionCalculatorTests
{
    public static TheoryData<int> NegativeYears => [-1, -30];

    public static TheoryData<int> YearsFewerThanOne => [0, -1];

    public static TheoryData<decimal> IncreasesOfMinus100PercentOrLower => [-1m, -1.5m];

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new PensionCalculator(null!));

    [Theory]
    [MemberData(nameof(NegativeYears))]
    public void Rejects_negative_accumulation_years(int years) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new PensionCalculator(Options() with { AccumulationYears = years }));

    [Theory]
    [MemberData(nameof(YearsFewerThanOne))]
    public void Rejects_fewer_than_one_payout_year(int years) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new PensionCalculator(Options() with { PayoutYears = years }));

    [Fact]
    public void Rejects_a_negative_contribution() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new PensionCalculator(Options() with { Contribution = -0.01m }));

    [Theory]
    [MemberData(nameof(IncreasesOfMinus100PercentOrLower))]
    public void Rejects_an_annual_contribution_increase_of_minus_100_percent_or_lower(decimal increase) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new PensionCalculator(Options() with { AnnualContributionIncrease = increase }));

    [Fact]
    public void Rejects_a_ranged_return_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() =>
            new PensionCalculator(Options() with { AnnualInterestRate = Rate.Range(0.02m, 0.08m) }));

    [Fact]
    public void Rejects_a_ranged_inflation_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() =>
            new PensionCalculator(Options() with { AnnualInflationRate = Rate.Range(0.01m, 0.03m) }));

    [Fact]
    public void Accepts_ranges_with_a_rate_selector() =>
        Should.NotThrow(() => new PensionCalculator(
            Options() with
            {
                AnnualInterestRate = Rate.Range(0.02m, 0.08m),
                AnnualInflationRate = Rate.Range(0.01m, 0.03m),
            },
            new ScenarioRateSelector(Scenario.Average)));

    [Fact]
    public void Accepts_no_accumulation_years_and_no_contribution() =>
        Should.NotThrow(() => new PensionCalculator(Options() with { AccumulationYears = 0, Contribution = 0m }));

    [Fact]
    public void Next_rejects_a_ranged_return_without_a_rate_selector()
    {
        var simulation = new PensionCalculator(Options()).StartSimulation(10_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InterestRate = Rate.Range(0.02m, 0.08m) }));
    }

    [Fact]
    public void Next_rejects_a_ranged_inflation_without_a_rate_selector()
    {
        var simulation = new PensionCalculator(Options()).StartSimulation(10_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InflationRate = Rate.Range(0.01m, 0.03m) }));
    }

    [Fact]
    public void A_rejected_rate_leaves_the_simulation_as_it_was()
    {
        var calculator = new PensionCalculator(Options());
        var simulation = calculator.StartSimulation(10_000m);
        simulation.Adjust(500m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InflationRate = Rate.Range(0.01m, 0.03m) }));

        simulation.PeriodsCompleted.ShouldBe(0);
        simulation.Next().ShouldBe(calculator.CalculateFinal(10_000m, [new PeriodInput { AdjustmentAtStart = 500m }]));
    }

    [Fact]
    public void Rejects_a_negative_starting_amount()
    {
        var calculator = new PensionCalculator(Options());

        Should.Throw<ArgumentOutOfRangeException>(() => calculator.StartSimulation(-0.01m));
        Should.Throw<ArgumentOutOfRangeException>(() => calculator.CalculatePeriods(-1_000m, 5));
        Should.Throw<ArgumentOutOfRangeException>(() => calculator.CalculateFinal(-1_000m, 5));
    }

    [Fact]
    public void Accepts_a_starting_amount_of_zero() =>
        Should.NotThrow(() => new PensionCalculator(Options()).CalculatePeriods(0m, 5));

    [Theory]
    [MemberData(nameof(YearsFewerThanOne))]
    public void CalculatePeriods_rejects_fewer_than_one_year(int years) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new PensionCalculator(Options()).CalculatePeriods(10_000m, years));

    [Fact]
    public void CalculatePeriods_rejects_null_inputs() =>
        Should.Throw<ArgumentNullException>(() => new PensionCalculator(Options()).CalculatePeriods(10_000m, null!));

    [Fact]
    public void CalculatePeriods_rejects_empty_inputs() =>
        Should.Throw<ArgumentException>(() => new PensionCalculator(Options()).CalculatePeriods(10_000m, []));

    [Fact]
    public void Keeps_its_options()
    {
        var options = Options();

        new PensionCalculator(options).Options.ShouldBeSameAs(options);
    }

    [Fact]
    public void Period_is_always_a_year() =>
        new PensionCalculator(Options()).Period.ShouldBe(Period.Year);

    [Fact]
    public void The_results_report_annual_rates()
    {
        var result = Pensions.Calculator(0.06m, accumulationYears: 10, payoutYears: 10, annualInflationRate: 0.02m)
            .CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.06m);
        result.InflationRate.ShouldBe(0.02m);
        result.Interest.Nominal.ShouldBe(60m);
        result.PriceIndex.ShouldBe(1.02m);
    }

    private static PensionOptions Options() =>
        Pensions.Options(0.05m, accumulationYears: 10, payoutYears: 10, contribution: 1_000m);
}
