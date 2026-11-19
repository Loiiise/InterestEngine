namespace InterestEngine.Pension.Tests;

// The calculator picks the rates of every year once, from one rate path per simulation, for both routes. The recording
// selector picks the lowest return and the highest inflation.
public class RatePathTests
{
    [Fact]
    public void Starts_one_yearly_rate_path_per_calculation_for_both_routes()
    {
        var selector = new RecordingRateSelector();
        var calculator = new PensionCalculator(Options(), selector);

        calculator.CalculatePeriods(10_000m, 3);
        calculator.CalculatePeriods(10_000m, 3);

        selector.StartedPaths.ShouldBe([Period.Year, Period.Year]);
    }

    [Fact]
    public void Asks_the_path_once_a_year_for_the_return_and_the_inflation()
    {
        var selector = new RecordingRateSelector();
        var interest = Rate.Range(0.02m, 0.08m);
        var inflation = Rate.Range(0.01m, 0.03m);
        var options = Options() with { AnnualInterestRate = interest, AnnualInflationRate = inflation };

        new PensionCalculator(options, selector).CalculatePeriods(10_000m, 3);

        selector.Requests.ShouldBe([(1, interest, inflation), (1, interest, inflation), (1, interest, inflation)]);
    }

    [Fact]
    public void Without_inflation_asks_the_path_for_0_percent()
    {
        var selector = new RecordingRateSelector();

        new PensionCalculator(Options(), selector).CalculatePeriods(10_000m, 1);

        selector.Requests.ShouldBe([(1, Rate.Fixed(0.05m), Rate.Fixed(0m))]);
    }

    [Fact]
    public void Asks_the_path_for_the_rates_passed_in_instead()
    {
        var selector = new RecordingRateSelector();
        var options = Options() with { AnnualInterestRate = Rate.Range(0.02m, 0.08m) };

        new PensionCalculator(options, selector).CalculatePeriods(
            10_000m,
            [new PeriodInput { InterestRate = Rate.Fixed(0.04m), InflationRate = Rate.Fixed(0.03m) }]);

        selector.Requests.ShouldBe([(1, Rate.Fixed(0.04m), Rate.Fixed(0.03m))]);
    }

    [Fact]
    public void Both_routes_take_the_rates_the_path_picks()
    {
        var selector = new RecordingRateSelector();
        var options = Options() with
        {
            AnnualInterestRate = Rate.Range(0.02m, 0.08m),
            AnnualInflationRate = Rate.Range(0.01m, 0.03m),
        };

        var result = new PensionCalculator(options, selector).CalculateFinal(10_000m, 1);

        result.InterestRate.ShouldBe(0.02m);
        result.InflationRate.ShouldBe(0.03m);
        result.Interest.Nominal.ShouldBe(220m);
        result.Alternative.InterestRate.ShouldBe(0.02m);
        result.Alternative.InflationRate.ShouldBe(0.03m);
        result.Alternative.Interest.Nominal.ShouldBe(220m);
    }

    private static PensionOptions Options() =>
        Pensions.Options(0.05m, accumulationYears: 10, payoutYears: 10, contribution: 1_000m);
}
