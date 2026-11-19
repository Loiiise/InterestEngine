namespace InterestEngine.Pension.Tests;

// A contribution is made at the start of its year, so it is deflated by the price index at the start of the year; a
// payout is made at the end, so it is deflated by the price index at the end. 10 % inflation keeps the hand-checked
// values exact.
public class InflationTests
{
    [Fact]
    public void Without_inflation_real_amounts_equal_nominal_ones()
    {
        var results = Pensions.Calculator(0.05m, accumulationYears: 5, payoutYears: 5, contribution: 1_000m)
            .CalculatePeriods(10_000m, 10);

        foreach (var result in results)
        foreach (var route in new[] { Pensions.PensionPot(result), result.Alternative })
        {
            route.InflationRate.ShouldBe(0m);
            route.PriceIndex.ShouldBe(1m);
            route.Contribution.Real.ShouldBe(route.Contribution.Nominal);
            route.Payout.Real.ShouldBe(route.Payout.Nominal);
            route.Interest.Real.ShouldBe(route.Interest.Nominal);
            route.ClosingBalance.Real.ShouldBe(route.ClosingBalance.Nominal);
            route.TotalContributions.Real.ShouldBe(route.TotalContributions.Nominal);
            route.TotalPayouts.Real.ShouldBe(route.TotalPayouts.Nominal);
        }
    }

    [Fact]
    public void A_contribution_is_deflated_by_the_price_index_at_the_start_of_its_year()
    {
        // The price index is 1 at the start of year 1 and 1.1 at the start of year 2.
        var results = Pensions.Calculator(
                0m,
                accumulationYears: 2,
                payoutYears: 1,
                contribution: 110m,
                annualInflationRate: 0.1m)
            .CalculatePeriods(0m, 2);

        results.Select(r => r.Contribution).ShouldBe([new Amount(110m, 110m), new Amount(110m, 100m)]);
        results[^1].TotalContributions.ShouldBe(new Amount(220m, 210m));
    }

    [Fact]
    public void A_payout_is_deflated_by_the_price_index_at_the_end_of_its_year()
    {
        // The price index is 1.1 at the end of year 1 and 1.21 at the end of year 2.
        var results = Pensions.Calculator(0m, accumulationYears: 0, payoutYears: 2, annualInflationRate: 0.1m)
            .CalculatePeriods(242m, 2);

        results.Select(r => r.Payout).ShouldBe([new Amount(121m, 110m), new Amount(121m, 100m)]);
        results[^1].TotalPayouts.ShouldBe(new Amount(242m, 210m));
    }

    [Fact]
    public void The_pot_is_deflated_by_the_price_index_at_the_end_of_the_year() =>
        Pensions.Calculator(0.1m, accumulationYears: 1, payoutYears: 1, contribution: 100m, annualInflationRate: 0.1m)
            .CalculateFinal(1_000m, 1)
            .ClosingBalance.ShouldBe(new Amount(1_210m, 1_100m));

    [Fact]
    public void The_price_index_compounds_every_year() =>
        Pensions.Calculator(0.04m, accumulationYears: 10, payoutYears: 10, annualInflationRate: 0.02m)
            .CalculatePeriods(1_000m, 3)
            .Select(r => r.PriceIndex).ShouldBe([1.02m, 1.0404m, 1.061208m]);

    [Fact]
    public void Contributions_that_rise_with_inflation_keep_their_real_value()
    {
        var results = Pensions.Calculator(
                0.05m,
                accumulationYears: 10,
                payoutYears: 1,
                contribution: 100m,
                annualContributionIncrease: 0.02m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(1_000m, 10);

        foreach (var result in results)
        {
            result.Contribution.Real.ShouldBeApproximately(100m);
        }
    }

    [Fact]
    public void The_real_totals_are_every_contribution_and_payout_deflated()
    {
        var results = Pensions.Calculator(
                0.06m,
                accumulationYears: 10,
                payoutYears: 20,
                contribution: 1_000m,
                annualContributionIncrease: 0.03m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(5_000m, 30);

        var final = results[^1];
        final.TotalContributions.Real.ShouldBeApproximately(
            PensionOracle.DeflatedAtStart(results.Select(r => r.Contribution.Nominal), 0.02m),
            final.TotalContributions.Nominal);
        final.TotalPayouts.Real.ShouldBeApproximately(
            PensionOracle.DeflatedAtEnd(results.Select(r => r.Payout.Nominal), 0.02m),
            final.TotalPayouts.Nominal);
        final.TotalPayouts.Real.ShouldBeLessThan(final.TotalPayouts.Nominal);
    }

    [Fact]
    public void Higher_inflation_lowers_the_real_payouts_but_not_the_nominal_ones()
    {
        var low = Pensions.Calculator(0.05m, 20, 20, contribution: 2_000m, annualInflationRate: 0.01m)
            .CalculateFinal(0m, 40);
        var high = Pensions.Calculator(0.05m, 20, 20, contribution: 2_000m, annualInflationRate: 0.03m)
            .CalculateFinal(0m, 40);

        high.TotalPayouts.Nominal.ShouldBe(low.TotalPayouts.Nominal);
        high.TotalPayouts.Real.ShouldBeLessThan(low.TotalPayouts.Real);
        high.TotalContributions.Real.ShouldBeLessThan(low.TotalContributions.Real);
    }

    [Fact]
    public void The_real_return_follows_the_Fisher_equation()
    {
        var results = Pensions.Calculator(0.06m, 2, 2, contribution: 100m, annualInflationRate: 0.02m)
            .CalculatePeriods(1_000m, 4);

        foreach (var result in results)
        {
            result.RealInterestRate.ShouldBeApproximately(Oracle.FisherRate(0.06m, 0.02m));
            result.Alternative.RealInterestRate.ShouldBe(result.RealInterestRate);
        }
    }
}
