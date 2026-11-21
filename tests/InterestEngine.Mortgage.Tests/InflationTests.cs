namespace InterestEngine.Mortgage.Tests;

// Payments are made at the end of the month, so they are deflated by the price index at the end of the month.
public class InflationTests
{
    [Fact]
    public void Without_inflation_real_amounts_equal_nominal_ones()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.048m, termInMonths: 24)
            .CalculatePeriods(100_000m, 24);

        foreach (var result in results)
        {
            result.InflationRate.ShouldBe(0m);
            result.PriceIndex.ShouldBe(1m);
            result.Payment.Real.ShouldBe(result.Payment.Nominal);
            result.Repayment.Real.ShouldBe(result.Repayment.Nominal);
            result.Interest.Real.ShouldBe(result.Interest.Nominal);
            result.ClosingBalance.Real.ShouldBe(result.ClosingBalance.Nominal);
            result.TotalPayments.Real.ShouldBe(result.TotalPayments.Nominal);
            result.TotalInterest.Real.ShouldBe(result.TotalInterest.Nominal);
        }
    }

    [Fact]
    public void Payments_are_deflated_by_the_price_index_at_the_end_of_the_month()
    {
        // With 1 % inflation a month the price index is 1.01^t at the end of month t.
        var results = Mortgages.Calculator(
                MortgageRepaymentType.InterestOnly,
                0.12m,
                termInMonths: 12,
                annualInflationRate: Mortgages.OnePercentAMonth)
            .CalculatePeriods(1_200m, 12);

        for (var month = 1; month <= 12; month++)
        {
            var result = results[month - 1];
            var priceIndex = DecimalMath.Pow(1.01m, month);
            result.PriceIndex.ShouldBeApproximately(priceIndex);
            result.Payment.Real.ShouldBeApproximately(result.Payment.Nominal / priceIndex);
            result.Repayment.Real.ShouldBeApproximately(result.Repayment.Nominal / priceIndex);
            result.Interest.Real.ShouldBeApproximately(result.Interest.Nominal / priceIndex);
        }
    }

    [Fact]
    public void Monthly_inflation_compounds_to_the_annual_inflation()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.04m, annualInflationRate: 0.02m)
            .CalculatePeriods(100_000m, 24);

        results[11].PriceIndex.ShouldBeApproximately(1.02m);
        results[23].PriceIndex.ShouldBeApproximately(1.0404m);
    }

    [Fact]
    public void The_real_cost_is_the_amount_of_every_month_deflated()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.048m, annualInflationRate: Mortgages.OnePercentAMonth)
            .CalculatePeriods(200_000m, 360);

        var final = results[^1];
        final.TotalInterest.Real.ShouldBeApproximately(
            MortgageOracle.Deflated(results.Select(r => r.Interest.Nominal), 0.01m),
            final.TotalInterest.Nominal);
        final.TotalPayments.Real.ShouldBeApproximately(
            MortgageOracle.Deflated(results.Select(r => r.Payment.Nominal), 0.01m),
            final.TotalPayments.Nominal);
        final.TotalInterest.Real.ShouldBeLessThan(final.TotalInterest.Nominal);
    }

    [Fact]
    public void Higher_inflation_lowers_the_real_cost_but_not_the_nominal_cost()
    {
        var low = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.04m, annualInflationRate: 0.01m)
            .CalculateFinal(300_000m, 360);
        var high = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.04m, annualInflationRate: 0.03m)
            .CalculateFinal(300_000m, 360);

        high.TotalInterest.Nominal.ShouldBe(low.TotalInterest.Nominal);
        high.TotalPayments.Nominal.ShouldBe(low.TotalPayments.Nominal);
        high.TotalInterest.Real.ShouldBeLessThan(low.TotalInterest.Real);
        high.TotalPayments.Real.ShouldBeLessThan(low.TotalPayments.Real);
    }

    [Fact]
    public void The_real_interest_rate_follows_the_Fisher_equation()
    {
        var results = Mortgages.Calculator(
                MortgageRepaymentType.Linear,
                0.06m,
                termInMonths: 12,
                annualInflationRate: Mortgages.OnePercentAMonth)
            .CalculatePeriods(1_200m, 12);

        foreach (var result in results)
        {
            result.RealInterestRate.ShouldBeApproximately(Oracle.FisherRate(0.005m, 0.01m));
        }
    }
}
