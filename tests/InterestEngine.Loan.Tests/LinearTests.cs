namespace InterestEngine.Loan.Tests;

// Monthly loans here use the nominal convention: 1.2 %, 6 % and 12 % a year are exactly 0.1 %, 0.5 % and 1 % a month.
public class LinearTests
{
    public static TheoryData<decimal, decimal, int> Schedules => Grid.Of(
        [10_000m, 23_456.78m],
        [0m, 0.012m, 0.06m, 0.12m],
        [1, 12, 60]);

    [Fact]
    public void Repays_the_same_every_month_plus_interest_on_the_debt_still_owed()
    {
        // 1,200 over 12 months at 1 % a month: 100 a month, plus 1 % of what is still owed.
        var results = Loans.Monthly(LoanRepaymentType.Linear, 0.12m, termInPeriods: 12)
            .CalculatePeriods(1_200m, 12);

        results.Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 100m);
        results.Select(r => r.Interest.Nominal).ShouldBe([12m, 11m, 10m, 9m, 8m, 7m, 6m, 5m, 4m, 3m, 2m, 1m]);
        results.Select(r => r.Payment.Nominal)
            .ShouldBe([112m, 111m, 110m, 109m, 108m, 107m, 106m, 105m, 104m, 103m, 102m, 101m]);
        results.Select(r => r.ClosingBalance.Nominal)
            .ShouldBe([1_100m, 1_000m, 900m, 800m, 700m, 600m, 500m, 400m, 300m, 200m, 100m, 0m]);
        results[^1].TotalInterest.Nominal.ShouldBe(78m);
        results[^1].TotalPayments.Nominal.ShouldBe(1_278m);
        results[^1].TotalRepayments.Nominal.ShouldBe(1_200m);
    }

    [Fact]
    public void A_yearly_loan_repays_the_same_every_year()
    {
        var results = Loans.Yearly(LoanRepaymentType.Linear, 0.1m, termInPeriods: 4)
            .CalculatePeriods(1_000m, 4);

        results.Select(r => r.Payment.Nominal).ShouldBe([350m, 325m, 300m, 275m]);
        results.Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 250m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(Schedules))]
    public void Every_repayment_is_the_amount_borrowed_divided_by_the_term(
        decimal principal,
        decimal annualRate,
        int months)
    {
        var results = Loans.Monthly(LoanRepaymentType.Linear, annualRate, months)
            .CalculatePeriods(principal, months);

        foreach (var result in results)
        {
            result.Repayment.Nominal.ShouldBeApproximately(principal / months, principal);
        }
    }

    [Theory]
    [MemberData(nameof(Schedules))]
    public void Every_month_charges_interest_on_the_debt_still_owed(decimal principal, decimal annualRate, int months)
    {
        var results = Loans.Monthly(LoanRepaymentType.Linear, annualRate, months)
            .CalculatePeriods(principal, months);

        for (var month = 1; month <= months; month++)
        {
            results[month - 1].Interest.Nominal.ShouldBeApproximately(
                LoanOracle.LinearInterest(principal, annualRate / 12m, months, month),
                principal);
        }
    }

    [Theory]
    [MemberData(nameof(Schedules))]
    public void The_interest_adds_up_to_the_rate_on_the_average_debt(decimal principal, decimal annualRate, int months)
    {
        var result = Loans.Monthly(LoanRepaymentType.Linear, annualRate, months)
            .CalculateFinal(principal, months);

        result.TotalInterest.Nominal.ShouldBeApproximately(
            LoanOracle.LinearTotalInterest(principal, annualRate / 12m, months),
            principal);
        result.TotalRepayments.Nominal.ShouldBeApproximately(principal);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void The_payment_goes_down_every_month()
    {
        var results = Loans.Monthly(LoanRepaymentType.Linear, 0.06m, termInPeriods: 60)
            .CalculatePeriods(15_000m, 60);

        for (var month = 1; month < results.Count; month++)
        {
            results[month].Payment.Nominal.ShouldBeLessThan(results[month - 1].Payment.Nominal);
        }
    }

    [Fact]
    public void A_rate_far_below_0_percent_pays_nothing_and_lets_the_negative_interest_lower_the_debt()
    {
        var results = Loans.Monthly(LoanRepaymentType.Linear, -0.6m, termInPeriods: 60)
            .CalculatePeriods(6_000m, 2);

        // -60 % a year, nominal, is -5 % a month. Month 1 would repay 6,000 / 60 = 100 and pay -300 interest, -200 in
        // all, so the loan pays nothing and the negative interest lowers the debt.
        results[0].Payment.Nominal.ShouldBe(0m);
        results[0].Interest.Nominal.ShouldBe(-300m);
        results[0].Repayment.Nominal.ShouldBe(300m);
        results[0].ClosingBalance.Nominal.ShouldBe(5_700m);
    }
}
