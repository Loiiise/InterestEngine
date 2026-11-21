namespace InterestEngine.Mortgage.Tests;

// The calculator picks the rates of every month once, from one rate path per simulation, for all of its parts. The
// recording selector picks the lowest follow-up rate and the highest inflation.
public class RatePathTests
{
    [Fact]
    public void Starts_one_monthly_rate_path_per_calculation_whatever_the_number_of_parts()
    {
        var selector = new RecordingRateSelector();
        var calculator = new MortgageCalculator(TwoParts(), selector);

        calculator.CalculatePeriods(350_000m, 3);
        calculator.CalculatePeriods(350_000m, 3);

        selector.StartedPaths.ShouldBe([Period.Month, Period.Month]);
    }

    [Fact]
    public void Asks_the_path_once_a_month_for_the_follow_up_rate_and_the_inflation()
    {
        var selector = new RecordingRateSelector();
        var followUp = Rate.Range(0.03m, 0.06m);
        var inflation = Rate.Range(0.01m, 0.02m);
        var options = TwoParts() with { FollowUpAnnualInterestRate = followUp, AnnualInflationRate = inflation };

        new MortgageCalculator(options, selector).CalculatePeriods(350_000m, 3);

        selector.Requests.ShouldBe([(1, followUp, inflation), (1, followUp, inflation), (1, followUp, inflation)]);
    }

    [Fact]
    public void Asks_the_path_for_the_rates_passed_in_instead()
    {
        var selector = new RecordingRateSelector();
        var options = TwoParts() with { FollowUpAnnualInterestRate = Rate.Range(0.03m, 0.06m) };

        new MortgageCalculator(options, selector).CalculatePeriods(
            350_000m,
            [new PeriodInput { InterestRate = Rate.Fixed(0.05m), InflationRate = Rate.Fixed(0.03m) }]);

        selector.Requests.ShouldBe([(1, Rate.Fixed(0.05m), Rate.Fixed(0.03m))]);
    }

    [Fact]
    public void Every_part_fixed_again_takes_the_annual_follow_up_rate_the_path_picks()
    {
        var selector = new RecordingRateSelector();
        var options = Mortgages.Options(
                MortgageRepaymentType.InterestOnly,
                0.06m,
                termInMonths: 12,
                fixedRatePeriodInMonths: 1,
                additionalParts:
                [
                    Mortgages.Part(1_000m, MortgageRepaymentType.InterestOnly, 0.48m, termInMonths: 12, fixedRatePeriodInMonths: 1),
                ])
            with
            {
                FollowUpAnnualInterestRate = Rate.Range(0.12m, 0.24m),
                AnnualInflationRate = Rate.Range(0m, Mortgages.OnePercentAMonth),
            };

        var results = new MortgageCalculator(options, selector).CalculatePeriods(2_000m, 2);

        results[0].Parts.Select(p => p.InterestRate).ShouldBe([0.005m, 0.04m]);
        results[1].Parts.Select(p => p.InterestRate).ShouldBe([0.01m, 0.01m]);
        results[1].InflationRate.ShouldBe(0.01m, 1e-25m);
    }

    private static MortgageOptions TwoParts() =>
        Mortgages.Options(
            MortgageRepaymentType.Annuity,
            0.04m,
            additionalParts: [Mortgages.Part(100_000m, MortgageRepaymentType.InterestOnly, 0.05m)]);
}
