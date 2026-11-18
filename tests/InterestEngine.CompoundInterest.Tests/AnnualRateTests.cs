namespace InterestEngine.CompoundInterest.Tests;

// Every rate the calculator takes is annual; the results report the rates per period.
public class AnnualRateTests
{
    public static TheoryData<AnnualRateConvention> Conventions => [.. Enum.GetValues<AnnualRateConvention>()];

    public static TheoryData<decimal, decimal, int> EffectiveGrowth => Grid.Of(
        [1_000m, 12_345.67m],
        [0m, 0.001m, 0.035m, 0.07m, 0.25m, -0.03m],
        [1, 10, 30]);

    public static TheoryData<decimal, int> NominalGrowth => Grid.Of(
        [0.012m, 0.048m, 0.12m],
        [1, 12, 360]);

    [Theory]
    [MemberData(nameof(Conventions))]
    public void A_yearly_calculation_takes_the_annual_rate_as_it_is(AnnualRateConvention convention)
    {
        var results = Calculators.Calculator(0.05m, convention: convention).CalculatePeriods(1_000m, 2);

        results.Select(r => r.InterestRate).ShouldBe([0.05m, 0.05m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_050m, 1_102.5m]);
    }

    [Theory]
    [MemberData(nameof(EffectiveGrowth))]
    public void Monthly_periods_compound_to_the_effective_annual_rate(decimal amount, decimal annualRate, int years)
    {
        var result = Calculators.Calculator(annualRate, Period.Month).CalculateFinal(amount, years * 12);

        result.ClosingBalance.Nominal.ShouldBeApproximately(Oracle.Compound(amount, annualRate, years));
    }

    [Fact]
    public void Without_a_convention_the_interest_rate_is_effective()
    {
        var options = new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = Rate.Fixed(0.06m) };

        new CompoundInterestCalculator(options).CalculateFinal(1_000m, 12)
            .ClosingBalance.Nominal.ShouldBeApproximately(1_060m);
    }

    [Fact]
    public void One_percent_a_month_is_an_effective_annual_rate_of_12_68_percent()
    {
        var results = Calculators.Calculator(Calculators.OnePercentAMonth, Period.Month).CalculatePeriods(200m, 2);

        foreach (var result in results)
        {
            result.InterestRate.ShouldBe(0.01m, 1e-25m);
        }

        results[^1].ClosingBalance.Nominal.ShouldBeApproximately(204.02m);
    }

    [Theory]
    [MemberData(nameof(NominalGrowth))]
    public void A_nominal_annual_rate_is_split_evenly_over_the_months(decimal annualRate, int months)
    {
        var result = Calculators.Calculator(annualRate, Period.Month, convention: AnnualRateConvention.Nominal)
            .CalculateFinal(1_000m, months);

        result.InterestRate.ShouldBe(annualRate / 12m);
        result.ClosingBalance.Nominal.ShouldBeApproximately(Oracle.Compound(1_000m, annualRate / 12m, months));
    }

    [Fact]
    public void Monthly_nominal_compounding_earns_more_than_the_annual_rate() =>
        Calculators.Calculator(0.12m, Period.Month, convention: AnnualRateConvention.Nominal)
            .CalculateFinal(1_000m, 12)
            .ClosingBalance.Nominal.ShouldBe(1_126.825030131969720661201m);

    [Fact]
    public void Monthly_inflation_compounds_to_the_annual_inflation()
    {
        var result = Calculators.Calculator(0.05m, Period.Month, annualInflationRate: 0.02m).CalculateFinal(1_000m, 24);

        result.PriceIndex.ShouldBeApproximately(1.0404m);
        result.ClosingBalance.Nominal.ShouldBeApproximately(1_102.5m);
        result.ClosingBalance.Real.ShouldBeApproximately(1_102.5m / 1.0404m);
    }

    [Fact]
    public void Inflation_is_effective_even_when_the_interest_rate_is_nominal()
    {
        var result = Calculators.Calculator(
                0.12m,
                Period.Month,
                annualInflationRate: Calculators.OnePercentAMonth,
                convention: AnnualRateConvention.Nominal)
            .CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.01m);
        result.InflationRate.ShouldBe(0.01m, 1e-25m);
    }

    [Fact]
    public void Rates_in_a_period_input_are_annual()
    {
        var simulation = Calculators.Calculator(0.05m, Period.Month).StartSimulation(1_000m);

        var result = simulation.Next(new PeriodInput
        {
            InterestRate = Rate.Fixed(Calculators.OnePercentAMonth),
            InflationRate = Rate.Fixed(Calculators.OnePercentAMonth),
        });

        result.InterestRate.ShouldBe(0.01m, 1e-25m);
        result.InflationRate.ShouldBe(0.01m, 1e-25m);
    }

    [Fact]
    public void A_scenario_rate_selector_picks_from_the_annual_range()
    {
        // The average of 0-10 % a year is 5 % a year, also when it is credited every month.
        var calculator = new CompoundInterestCalculator(
            new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = Rate.Range(0m, 0.1m) },
            new ScenarioRateSelector(Scenario.Average));

        calculator.CalculateFinal(1_000m, 12).ClosingBalance.Nominal.ShouldBeApproximately(1_050m);
    }
}
