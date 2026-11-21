namespace InterestEngine.Mortgage.Tests;

// 1.2 %, 6 % and 12 % a year, nominal, are exactly 0.1 %, 0.5 % and 1 % a month, so every month's interest is exact.
public class InterestOnlyTests
{
    public static TheoryData<decimal, decimal, int> Loans => Grid.Of(
        [100_000m, 312_345.67m],
        [0m, 0.012m, 0.06m, 0.12m],
        [1, 12, 360]);

    [Fact]
    public void Pays_only_interest_until_the_last_month_repays_everything()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 12)
            .CalculatePeriods(1_200m, 12);

        results.Take(11).Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 12m);
        results.Take(11).Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 0m);
        results.Take(11).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == 1_200m);
        results[^1].Payment.Nominal.ShouldBe(1_212m);
        results[^1].Repayment.Nominal.ShouldBe(1_200m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
        results[^1].TotalInterest.Nominal.ShouldBe(144m);
        results[^1].TotalPayments.Nominal.ShouldBe(1_344m);
        results[^1].TotalRepayments.Nominal.ShouldBe(1_200m);
    }

    [Theory]
    [MemberData(nameof(Loans))]
    public void The_debt_stays_the_same_until_the_last_month(decimal principal, decimal annualRate, int months)
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, annualRate, months)
            .CalculatePeriods(principal, months);

        results.Take(months - 1).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == principal);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(Loans))]
    public void The_last_month_repays_the_whole_amount_borrowed(decimal principal, decimal annualRate, int months)
    {
        var result = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, annualRate, months)
            .CalculateFinal(principal, months);

        result.Repayment.Nominal.ShouldBeApproximately(principal);
        result.Payment.Nominal.ShouldBeApproximately(principal * (1m + annualRate / 12m));
    }

    [Theory]
    [MemberData(nameof(Loans))]
    public void The_interest_adds_up_to_a_months_interest_for_every_month_of_the_term(
        decimal principal,
        decimal annualRate,
        int months)
    {
        var result = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, annualRate, months)
            .CalculateFinal(principal, months);

        result.TotalInterest.Nominal.ShouldBeApproximately(principal * annualRate / 12m * months, principal);
        result.TotalRepayments.Nominal.ShouldBeApproximately(principal);
    }
}
