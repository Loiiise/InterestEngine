namespace InterestEngine.Mortgage.Tests;

public class MortgageCalculatorTests
{
    public static TheoryData<int> MonthsShorterThanOne => [0, -1];

    public static TheoryData<decimal> RatesOfMinus100PercentOrLower => [-1m, -1.5m];

    public static TheoryData<decimal> PrincipalsThatAreNotPositive => [0m, -1_000m];

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new MortgageCalculator(null!));

    [Fact]
    public void Rejects_an_undefined_repayment_type() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new MortgageCalculator(Options() with { RepaymentType = (MortgageRepaymentType)42 }));

    [Fact]
    public void Rejects_an_undefined_interest_rate_convention() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new MortgageCalculator(Options() with { InterestRateConvention = (AnnualRateConvention)42 }));

    [Theory]
    [MemberData(nameof(RatesOfMinus100PercentOrLower))]
    public void Rejects_an_agreed_rate_of_minus_100_percent_or_lower(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new MortgageCalculator(Options() with { AnnualInterestRate = rate }));

    [Theory]
    [MemberData(nameof(MonthsShorterThanOne))]
    public void Rejects_a_term_shorter_than_a_month(int months) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new MortgageCalculator(Options() with { TermInMonths = months }));

    [Theory]
    [MemberData(nameof(MonthsShorterThanOne))]
    public void Rejects_a_fixed_rate_period_shorter_than_a_month(int months) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new MortgageCalculator(Options() with { FixedRatePeriodInMonths = months }));

    [Fact]
    public void Rejects_null_additional_parts() =>
        Should.Throw<ArgumentException>(() => new MortgageCalculator(Options() with { AdditionalParts = null! }));

    [Fact]
    public void Rejects_a_null_additional_part() =>
        Should.Throw<ArgumentException>(() =>
            new MortgageCalculator(Options() with { AdditionalParts = [Part(), null!] }));

    [Theory]
    [MemberData(nameof(PrincipalsThatAreNotPositive))]
    public void Rejects_an_additional_part_whose_principal_is_not_positive(decimal principal) =>
        Should.Throw<ArgumentOutOfRangeException>(() => WithPart(Part() with { Principal = principal }));

    [Fact]
    public void Rejects_an_additional_part_with_an_undefined_repayment_type() =>
        Should.Throw<ArgumentOutOfRangeException>(() => WithPart(Part() with { RepaymentType = (MortgageRepaymentType)42 }));

    [Theory]
    [MemberData(nameof(RatesOfMinus100PercentOrLower))]
    public void Rejects_an_additional_part_with_an_agreed_rate_of_minus_100_percent_or_lower(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() => WithPart(Part() with { AnnualInterestRate = rate }));

    [Theory]
    [MemberData(nameof(MonthsShorterThanOne))]
    public void Rejects_an_additional_part_with_a_term_shorter_than_a_month(int months) =>
        Should.Throw<ArgumentOutOfRangeException>(() => WithPart(Part() with { TermInMonths = months }));

    [Theory]
    [MemberData(nameof(MonthsShorterThanOne))]
    public void Rejects_an_additional_part_with_a_fixed_rate_period_shorter_than_a_month(int months) =>
        Should.Throw<ArgumentOutOfRangeException>(() => WithPart(Part() with { FixedRatePeriodInMonths = months }));

    [Fact]
    public void Rejects_a_ranged_follow_up_rate_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() => new MortgageCalculator(
            Options() with { FollowUpAnnualInterestRate = Rate.Range(0.03m, 0.06m) }));

    [Fact]
    public void Rejects_a_ranged_inflation_without_a_rate_selector() =>
        Should.Throw<ArgumentException>(() => new MortgageCalculator(
            Options() with { AnnualInflationRate = Rate.Range(0.01m, 0.03m) }));

    [Fact]
    public void Accepts_ranges_with_a_rate_selector() =>
        Should.NotThrow(() => new MortgageCalculator(
            Options() with
            {
                FollowUpAnnualInterestRate = Rate.Range(0.03m, 0.06m),
                AnnualInflationRate = Rate.Range(0.01m, 0.03m),
            },
            new ScenarioRateSelector(Scenario.Average)));

    [Fact]
    public void Next_rejects_a_ranged_follow_up_rate_without_a_rate_selector()
    {
        var simulation = new MortgageCalculator(Options()).StartSimulation(100_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InterestRate = Rate.Range(0.03m, 0.06m) }));
    }

    [Fact]
    public void Next_rejects_a_ranged_inflation_without_a_rate_selector()
    {
        var simulation = new MortgageCalculator(Options()).StartSimulation(100_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InflationRate = Rate.Range(0.01m, 0.03m) }));
    }

    [Fact]
    public void A_rejected_rate_leaves_the_simulation_as_it_was()
    {
        var calculator = WithPart(Part());
        var simulation = calculator.StartSimulation(100_000m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InflationRate = Rate.Range(0.01m, 0.03m) }));

        simulation.PeriodsCompleted.ShouldBe(0);
        simulation.Next().ShouldBe(calculator.CalculateFinal(100_000m, 1));
    }

    [Fact]
    public void Rejects_a_starting_amount_below_the_additional_parts()
    {
        var calculator = WithPart(Part() with { Principal = 100_000m });

        Should.Throw<ArgumentOutOfRangeException>(() => calculator.StartSimulation(99_999.99m));
        Should.Throw<ArgumentOutOfRangeException>(() => calculator.CalculatePeriods(50_000m, 12));
        Should.Throw<ArgumentOutOfRangeException>(() => calculator.CalculateFinal(0m, 12));
    }

    [Fact]
    public void Rejects_a_negative_starting_amount() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new MortgageCalculator(Options()).StartSimulation(-1m));

    [Fact]
    public void Accepts_a_starting_amount_that_leaves_nothing_for_the_main_part()
    {
        var calculator = WithPart(Part() with { Principal = 100_000m });

        Should.NotThrow(() => calculator.CalculatePeriods(100_000m, 12));
    }

    [Theory]
    [MemberData(nameof(MonthsShorterThanOne))]
    public void CalculatePeriods_rejects_fewer_than_one_month(int months) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new MortgageCalculator(Options()).CalculatePeriods(100_000m, months));

    [Fact]
    public void CalculatePeriods_rejects_null_inputs() =>
        Should.Throw<ArgumentNullException>(() =>
            new MortgageCalculator(Options()).CalculatePeriods(100_000m, null!));

    [Fact]
    public void CalculatePeriods_rejects_empty_inputs() =>
        Should.Throw<ArgumentException>(() => new MortgageCalculator(Options()).CalculatePeriods(100_000m, []));

    [Fact]
    public void Keeps_its_options()
    {
        var options = Options();

        new MortgageCalculator(options).Options.ShouldBeSameAs(options);
    }

    [Fact]
    public void Period_is_always_a_month() =>
        new MortgageCalculator(Options()).Period.ShouldBe(Period.Month);

    [Fact]
    public void Without_a_convention_the_interest_rate_is_nominal()
    {
        var options = new MortgageOptions { RepaymentType = MortgageRepaymentType.InterestOnly, AnnualInterestRate = 0.12m };

        var result = new MortgageCalculator(options).CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.01m);
        result.Interest.Nominal.ShouldBe(10m);
    }

    [Fact]
    public void Under_the_effective_convention_twelve_monthly_rates_compound_to_the_annual_rate()
    {
        var result = Mortgages.Calculator(
                MortgageRepaymentType.InterestOnly,
                Mortgages.OnePercentAMonth,
                convention: AnnualRateConvention.Effective)
            .CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.01m, 1e-25m);
        result.Interest.Nominal.ShouldBe(10m, 1e-22m);
    }

    [Fact]
    public void Without_a_term_a_part_runs_30_years()
    {
        var options = new MortgageOptions { RepaymentType = MortgageRepaymentType.Linear, AnnualInterestRate = 0m };

        var results = new MortgageCalculator(options).CalculatePeriods(360_000m, 361);

        results[358].ClosingBalance.Nominal.ShouldBe(1_000m);
        results[359].ClosingBalance.Nominal.ShouldBe(0m);
        results[360].Payment.Nominal.ShouldBe(0m);
    }

    private static MortgageOptions Options() => Mortgages.Options(MortgageRepaymentType.Annuity, 0.04m);

    private static MortgagePart Part() => Mortgages.Part(50_000m, MortgageRepaymentType.InterestOnly, 0.05m);

    private static MortgageCalculator WithPart(MortgagePart part) => new(Options() with { AdditionalParts = [part] });
}
