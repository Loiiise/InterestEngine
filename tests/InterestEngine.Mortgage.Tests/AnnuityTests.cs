namespace InterestEngine.Mortgage.Tests;

// 1.2 %, 4.8 % and 12 % a year, nominal, are exactly 0.1 %, 0.4 % and 1 % a month.
public class AnnuityTests
{
    public static TheoryData<decimal, decimal, int> Annuities => Grid.Of(
        [100_000m, 312_345.67m],
        [0m, 0.012m, 0.048m, 0.12m],
        [1, 12, 360]);

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Every_payment_is_the_annuity_of_the_amount_borrowed(decimal principal, decimal annualRate, int months)
    {
        var payment = Oracle.AnnuityPayment(principal, annualRate / 12m, months);

        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, annualRate, months).CalculatePeriods(principal, months);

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
        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, annualRate, months).CalculatePeriods(principal, months);

        for (var month = 1; month <= months; month++)
        {
            results[month - 1].ClosingBalance.Nominal.ShouldBeApproximately(
                MortgageOracle.AnnuityDebt(principal, annualRate / 12m, months, month),
                principal);
        }
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void The_interest_adds_up_to_all_payments_minus_the_amount_borrowed(
        decimal principal,
        decimal annualRate,
        int months)
    {
        var interest = MortgageOracle.AnnuityTotalInterest(principal, annualRate / 12m, months);

        var result = Mortgages.Calculator(MortgageRepaymentType.Annuity, annualRate, months).CalculateFinal(principal, months);

        var scale = principal + interest;
        result.TotalInterest.Nominal.ShouldBeApproximately(interest, scale);
        result.TotalPayments.Nominal.ShouldBeApproximately(principal + interest, scale);
        result.TotalRepayments.Nominal.ShouldBeApproximately(principal, scale);
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Nothing_is_owed_after_the_last_payment(decimal principal, decimal annualRate, int months) =>
        Mortgages.Calculator(MortgageRepaymentType.Annuity, annualRate, months).CalculateFinal(principal, months)
            .ClosingBalance.Nominal.ShouldBe(0m);

    [Fact]
    public void The_interest_falls_and_the_repayment_rises_every_month()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.048m).CalculatePeriods(250_000m, 360);

        for (var month = 1; month < results.Count; month++)
        {
            results[month].Interest.Nominal.ShouldBeLessThan(results[month - 1].Interest.Nominal);
            results[month].Repayment.Nominal.ShouldBeGreaterThan(results[month - 1].Repayment.Nominal);
        }
    }

    [Fact]
    public void A_payment_is_its_interest_plus_its_repayment()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.12m).CalculatePeriods(300_000m, 360);

        results[0].Interest.Nominal.ShouldBe(3_000m);
        foreach (var result in results)
        {
            result.Repayment.Nominal.ShouldBe(result.Payment.Nominal - result.Interest.Nominal);
        }
    }

    [Fact]
    public void Without_interest_the_payment_spreads_the_amount_borrowed_over_the_term()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0m, termInMonths: 12).CalculatePeriods(1_200m, 12);

        results.Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 100m);
        results.Select(r => r.Interest.Nominal).ShouldAllBe(interest => interest == 0m);
        results.Select(r => r.ClosingBalance.Nominal)
            .ShouldBe(Enumerable.Range(1, 12).Select(month => 1_200m - 100m * month));
    }
}
