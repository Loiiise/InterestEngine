namespace InterestEngine.Core.Tests;

public class AnnualRateSelectorTests
{
    /// <summary>1.01^12 - 1: the effective annual rate of exactly 1 % a month.</summary>
    private const decimal OnePercentAMonth = 0.126825030131969720661201m;

    public static TheoryData<AnnualRateConvention> Conventions => [.. Enum.GetValues<AnnualRateConvention>()];

    [Fact]
    public void Rejects_an_undefined_convention() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new AnnualRateSelector(interestRateConvention: (AnnualRateConvention)42));

    [Theory]
    [MemberData(nameof(Conventions))]
    public void InterestRateConvention_comes_from_the_constructor(AnnualRateConvention convention) =>
        new AnnualRateSelector(interestRateConvention: convention).InterestRateConvention.ShouldBe(convention);

    [Fact]
    public void The_interest_rate_is_effective_unless_set_otherwise() =>
        new AnnualRateSelector().InterestRateConvention.ShouldBe(AnnualRateConvention.Effective);

    [Fact]
    public void StartPath_rejects_an_undefined_period() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new AnnualRateSelector().StartPath((Period)42));

    [Fact]
    public void Without_a_rate_selector_it_accepts_fixed_rates_only()
    {
        var path = new AnnualRateSelector().StartPath(Period.Month);

        Should.Throw<ArgumentException>(() => path.Next(Rate.Range(0.01m, 0.02m), Rate.Fixed(0m)));
        Should.Throw<ArgumentException>(() => path.Next(Rate.Fixed(0.01m), Rate.Range(0m, 0.02m)));
    }

    [Theory]
    [MemberData(nameof(Conventions))]
    public void A_yearly_path_returns_the_annual_rates(AnnualRateConvention convention) =>
        new AnnualRateSelector(interestRateConvention: convention).StartPath(Period.Year)
            .Next(Rate.Fixed(0.05m), Rate.Fixed(0.02m))
            .ShouldBe(new PeriodRates(0.05m, 0.02m));

    [Fact]
    public void A_monthly_path_converts_an_effective_interest_rate()
    {
        var rates = new AnnualRateSelector().StartPath(Period.Month)
            .Next(Rate.Fixed(OnePercentAMonth), Rate.Fixed(0m));

        rates.InterestRate.ShouldBe(0.01m, 1e-25m);
        rates.InflationRate.ShouldBe(0m);
    }

    [Fact]
    public void A_monthly_path_converts_a_nominal_interest_rate() =>
        new AnnualRateSelector(interestRateConvention: AnnualRateConvention.Nominal).StartPath(Period.Month)
            .Next(Rate.Fixed(0.12m), Rate.Fixed(0m))
            .ShouldBe(new PeriodRates(0.01m, 0m));

    [Theory]
    [MemberData(nameof(Conventions))]
    public void Inflation_always_converts_as_an_effective_rate(AnnualRateConvention convention) =>
        new AnnualRateSelector(interestRateConvention: convention).StartPath(Period.Month)
            .Next(Rate.Fixed(0m), Rate.Fixed(OnePercentAMonth))
            .InflationRate.ShouldBe(0.01m, 1e-25m);

    [Fact]
    public void Picks_the_annual_value_before_converting_it()
    {
        // The midpoint of 0-10 % a year is 5 % a year; the midpoint of the monthly bounds would be about 4.89 % a year.
        var rates = new AnnualRateSelector(new ScenarioRateSelector(Scenario.Average)).StartPath(Period.Month)
            .Next(Rate.Range(0m, 0.1m), Rate.Range(0m, 0.04m));

        DecimalMath.Pow(1m + rates.InterestRate, 12).ShouldBe(1.05m, 1e-24m);
        DecimalMath.Pow(1m + rates.InflationRate, 12).ShouldBe(1.02m, 1e-24m);
    }

    [Fact]
    public void Minimum_and_maximum_take_the_converted_bounds()
    {
        var interestRate = Rate.Range(0m, OnePercentAMonth);
        var inflationRate = Rate.Range(0m, OnePercentAMonth);

        var minimum = new AnnualRateSelector(new ScenarioRateSelector(Scenario.Minimum)).StartPath(Period.Month)
            .Next(interestRate, inflationRate);
        var maximum = new AnnualRateSelector(new ScenarioRateSelector(Scenario.Maximum)).StartPath(Period.Month)
            .Next(interestRate, inflationRate);

        minimum.InterestRate.ShouldBe(0m);
        minimum.InflationRate.ShouldBe(0.01m, 1e-25m);
        maximum.InterestRate.ShouldBe(0.01m, 1e-25m);
        maximum.InflationRate.ShouldBe(0m);
    }

    [Fact]
    public void A_random_rate_is_drawn_from_the_annual_range()
    {
        var selector = new AnnualRateSelector(
            new ScenarioRateSelector(Scenario.Random, new StubRandomSource(0.25m), RateMovement.Independent));

        var rates = selector.StartPath(Period.Month).Next(Rate.Range(0.02m, 0.06m), Rate.Fixed(0m));

        DecimalMath.Pow(1m + rates.InterestRate, 12).ShouldBe(1.03m, 1e-24m);
    }

    [Fact]
    public void Passes_the_period_and_the_annual_rates_on_to_the_rate_selector()
    {
        var recording = new RecordingRateSelector();
        var path = new AnnualRateSelector(recording).StartPath(Period.Month);

        path.Next(Rate.Range(0.02m, 0.06m), Rate.Fixed(0.03m));

        recording.StartedPaths.ShouldBe([Period.Month]);
        recording.Requests.ShouldBe([(1, Rate.Range(0.02m, 0.06m), Rate.Fixed(0.03m))]);
    }

    [Fact]
    public void Every_path_follows_a_path_of_its_own()
    {
        var recording = new RecordingRateSelector();
        var selector = new AnnualRateSelector(recording);
        var monthly = selector.StartPath(Period.Month);
        var yearly = selector.StartPath(Period.Year);

        yearly.Next(Rate.Fixed(0.05m), Rate.Fixed(0m));
        monthly.Next(Rate.Fixed(0.05m), Rate.Fixed(0m));

        recording.StartedPaths.ShouldBe([Period.Month, Period.Year]);
        recording.Requests.Select(request => request.Path).ShouldBe([2, 1]);
    }

    [Fact]
    public void Lets_an_engine_calculate_with_annual_rates()
    {
        var engine = new StandardInterestEngine(
            Engines.Options(0.06m, inflationRate: 0.02m, period: Period.Month),
            new AnnualRateSelector());

        var result = engine.CalculateFinal(1_000m, 12);

        result.ClosingBalance.Nominal.ShouldBeApproximately(1_060m);
        result.PriceIndex.ShouldBeApproximately(1.02m);
    }

    [Fact]
    public void Rates_in_a_period_input_are_annual_too()
    {
        var simulation = new StandardInterestEngine(Engines.Options(0.06m, period: Period.Month), new AnnualRateSelector())
            .StartSimulation(1_000m);

        var result = simulation.Next(new PeriodInput { InterestRate = Rate.Fixed(OnePercentAMonth) });

        result.InterestRate.ShouldBe(0.01m, 1e-25m);
        result.ClosingBalance.Nominal.ShouldBe(1_010m, 1e-21m);
    }
}
