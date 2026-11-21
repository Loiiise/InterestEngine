namespace InterestEngine.Loan.Tests;

// Real values are the nominal ones divided by the price index of the moment the money moves: the payment at the end of
// a period, an extra repayment at its start.
public class InflationTests
{
    [Fact]
    public void The_price_index_follows_the_inflation()
    {
        var results = Loans.Yearly(LoanRepaymentType.Linear, 0.1m, termInPeriods: 4, annualInflationRate: 0.1m)
            .CalculatePeriods(1_000m, 4);

        results.Select(r => r.InflationRate).ShouldAllBe(rate => rate == 0.1m);
        results.Select(r => r.PriceIndex).ShouldBe([1.1m, 1.21m, 1.331m, 1.4641m]);
    }

    [Fact]
    public void The_payment_the_repayment_and_the_debt_are_deflated_at_the_end_of_the_period()
    {
        var results = Loans.Yearly(LoanRepaymentType.Linear, 0.1m, termInPeriods: 4, annualInflationRate: 0.1m)
            .CalculatePeriods(1_000m, 4);

        foreach (var result in results)
        {
            result.Payment.Real.ShouldBe(result.Payment.Nominal / result.PriceIndex);
            result.Repayment.Real.ShouldBe(result.Repayment.Nominal / result.PriceIndex);
            result.ClosingBalance.Real.ShouldBe(result.ClosingBalance.Nominal / result.PriceIndex);
        }

        results[0].Payment.Real.ShouldBe(350m / 1.1m);
    }

    [Fact]
    public void Inflation_changes_no_nominal_figure()
    {
        var withInflation = Loans.Monthly(LoanRepaymentType.Annuity, 0.06m, termInPeriods: 60, annualInflationRate: 0.03m)
            .CalculatePeriods(15_000m, 60);
        var without = Loans.Monthly(LoanRepaymentType.Annuity, 0.06m, termInPeriods: 60).CalculatePeriods(15_000m, 60);

        withInflation.Select(r => r.Payment.Nominal).ShouldBe(without.Select(r => r.Payment.Nominal));
        withInflation.Select(r => r.Interest.Nominal).ShouldBe(without.Select(r => r.Interest.Nominal));
        withInflation.Select(r => r.ClosingBalance.Nominal).ShouldBe(without.Select(r => r.ClosingBalance.Nominal));
    }

    [Fact]
    public void The_real_total_adds_up_the_payments_each_deflated_when_it_was_made()
    {
        var results = Loans.Monthly(LoanRepaymentType.Annuity, 0.06m, termInPeriods: 60, annualInflationRate: 0.03m)
            .CalculatePeriods(15_000m, 60);

        var total = results[^1].TotalPayments;
        total.Real.ShouldBeApproximately(results.Sum(r => r.Payment.Nominal / r.PriceIndex));
        total.Real.ShouldBeLessThan(total.Nominal);
    }

    [Fact]
    public void An_extra_repayment_at_the_start_of_a_period_is_deflated_at_its_start()
    {
        var simulation = Loans.Yearly(LoanRepaymentType.Linear, 0.1m, termInPeriods: 4, annualInflationRate: 0.1m)
            .StartSimulation(1_000m);
        simulation.Run(1);

        // 750 is owed after a year; repaying 150 more leaves 600 over three years: 200 repaid plus 60 interest.
        simulation.Adjust(-150m);
        var result = simulation.Next();

        result.Payment.Nominal.ShouldBe(260m);
        result.Adjustment.ShouldBe(new Amount(-410m, -150m / 1.1m + -260m / 1.21m));
    }

    [Fact]
    public void Monthly_inflation_compounds_to_the_annual_rate()
    {
        var results = Loans.Monthly(LoanRepaymentType.Annuity, 0.06m, termInPeriods: 12, annualInflationRate: Loans.OnePercentAMonth)
            .CalculatePeriods(1_200m, 12);

        results[0].InflationRate.ShouldBe(0.01m, 1e-25m);
        results[^1].PriceIndex.ShouldBeApproximately(1m + Loans.OnePercentAMonth);
    }
}
