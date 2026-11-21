namespace InterestEngine.Loan.Tests;

// Monthly loans here use the nominal convention: 1.2 %, 6 %, 12 % and 24 % a year are exactly 0.1 %, 0.5 %, 1 % and
// 2 % a month.
public class AnnuityTests
{
    public static TheoryData<decimal, decimal, int> Annuities => Grid.Of(
        [10_000m, 23_456.78m],
        [0m, 0.012m, 0.06m, 0.12m, 0.24m],
        [1, 12, 60]);

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Every_payment_is_the_annuity_of_the_amount_borrowed(decimal principal, decimal annualRate, int months)
    {
        var payment = Oracle.AnnuityPayment(principal, annualRate / 12m, months);

        var results = Loans.Monthly(LoanRepaymentType.Annuity, annualRate, months).CalculatePeriods(principal, months);

        foreach (var result in results)
        {
            result.Payment.Nominal.ShouldBeApproximately(payment);
        }
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void The_debt_is_what_the_payments_still_to_come_are_worth(
        decimal principal,
        decimal annualRate,
        int months)
    {
        var results = Loans.Monthly(LoanRepaymentType.Annuity, annualRate, months).CalculatePeriods(principal, months);

        for (var month = 1; month <= months; month++)
        {
            results[month - 1].ClosingBalance.Nominal.ShouldBeApproximately(
                LoanOracle.AnnuityDebt(principal, annualRate / 12m, months, month),
                principal);
        }
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Nothing_is_owed_after_the_last_payment(decimal principal, decimal annualRate, int months) =>
        Loans.Monthly(LoanRepaymentType.Annuity, annualRate, months).CalculateFinal(principal, months)
            .ClosingBalance.Nominal.ShouldBe(0m);

    [Theory]
    [MemberData(nameof(Annuities))]
    public void The_interest_adds_up_to_all_payments_minus_the_amount_borrowed(
        decimal principal,
        decimal annualRate,
        int months)
    {
        var interest = LoanOracle.AnnuityTotalInterest(principal, annualRate / 12m, months);

        var result = Loans.Monthly(LoanRepaymentType.Annuity, annualRate, months).CalculateFinal(principal, months);

        var scale = principal + interest;
        result.TotalInterest.Nominal.ShouldBeApproximately(interest, scale);
        result.TotalPayments.Nominal.ShouldBeApproximately(principal + interest, scale);
        result.TotalRepayments.Nominal.ShouldBeApproximately(principal, scale);
    }

    [Fact]
    public void At_0_percent_every_payment_is_the_amount_borrowed_divided_by_the_term()
    {
        var results = Loans.Monthly(LoanRepaymentType.Annuity, 0m, termInPeriods: 12).CalculatePeriods(12_000m, 12);

        results.Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 1_000m);
        results.Select(r => r.Interest.Nominal).ShouldAllBe(interest => interest == 0m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_yearly_annuity_pays_once_a_year()
    {
        var payment = Oracle.AnnuityPayment(10_000m, 0.05m, 5);

        var results = Loans.Yearly(LoanRepaymentType.Annuity, 0.05m, termInPeriods: 5).CalculatePeriods(10_000m, 5);

        results.Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.05m);
        foreach (var result in results)
        {
            result.Payment.Nominal.ShouldBeApproximately(payment);
        }

        results[0].Interest.Nominal.ShouldBe(500m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void An_effective_rate_pays_the_annuity_of_its_monthly_rate()
    {
        // The default convention: 1.01^12 - 1 a year is 1 % a month.
        var payment = Oracle.AnnuityPayment(15_000m, 0.01m, 60);

        var results = Loans.Calculator(LoanRepaymentType.Annuity, Loans.OnePercentAMonth, termInPeriods: 60)
            .CalculatePeriods(15_000m, 60);

        foreach (var result in results)
        {
            result.Payment.Nominal.ShouldBeApproximately(payment);
        }

        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void The_interest_falls_and_the_repayment_rises_every_period()
    {
        var results = Loans.Monthly(LoanRepaymentType.Annuity, 0.06m, termInPeriods: 60).CalculatePeriods(15_000m, 60);

        for (var month = 1; month < results.Count; month++)
        {
            results[month].Interest.Nominal.ShouldBeLessThan(results[month - 1].Interest.Nominal);
            results[month].Repayment.Nominal.ShouldBeGreaterThan(results[month - 1].Repayment.Nominal);
        }
    }

    [Fact]
    public void A_payment_is_its_interest_plus_its_repayment()
    {
        var results = Loans.Monthly(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 60).CalculatePeriods(15_000m, 60);

        foreach (var result in results)
        {
            (result.Interest.Nominal + result.Repayment.Nominal).ShouldBeApproximately(result.Payment.Nominal);
        }
    }

    [Fact]
    public void A_rate_below_0_percent_still_repays_everything_in_the_term()
    {
        var results = Loans.Calculator(LoanRepaymentType.Annuity, -0.02m, termInPeriods: 36).CalculatePeriods(9_000m, 36);

        results.Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment > 0m);
        results.Select(r => r.Interest.Nominal).ShouldAllBe(interest => interest < 0m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
        results[^1].TotalRepayments.Nominal.ShouldBeApproximately(9_000m);
    }
}
