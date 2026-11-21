namespace InterestEngine.Mortgage.Tests;

// 1.2 %, 4.8 % and 12 % a year, nominal, are exactly 0.1 %, 0.4 % and 1 % a month.
public class LinearTests
{
    public static TheoryData<decimal, decimal, int> Loans => Grid.Of(
        [100_000m, 312_345.67m],
        [0m, 0.012m, 0.048m, 0.12m],
        [1, 12, 360]);

    [Fact]
    public void Repays_the_same_every_month_plus_interest_on_the_debt_still_owed()
    {
        // 1,200 over 12 months at 1 % a month: 100 a month, plus 1 % of what is still owed.
        var results = Mortgages.Calculator(MortgageRepaymentType.Linear, 0.12m, termInMonths: 12).CalculatePeriods(1_200m, 12);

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

    [Theory]
    [MemberData(nameof(Loans))]
    public void Every_repayment_is_the_amount_borrowed_divided_by_the_term(
        decimal principal,
        decimal annualRate,
        int months)
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Linear, annualRate, months).CalculatePeriods(principal, months);

        foreach (var result in results)
        {
            result.Repayment.Nominal.ShouldBeApproximately(principal / months, principal);
        }
    }

    [Theory]
    [MemberData(nameof(Loans))]
    public void Every_month_charges_interest_on_the_debt_still_owed(decimal principal, decimal annualRate, int months)
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Linear, annualRate, months).CalculatePeriods(principal, months);

        for (var month = 1; month <= months; month++)
        {
            results[month - 1].Interest.Nominal.ShouldBeApproximately(
                MortgageOracle.LinearInterest(principal, annualRate / 12m, months, month),
                principal);
        }
    }

    [Theory]
    [MemberData(nameof(Loans))]
    public void The_interest_adds_up_to_the_rate_on_the_average_debt(decimal principal, decimal annualRate, int months)
    {
        var interest = MortgageOracle.LinearTotalInterest(principal, annualRate / 12m, months);

        var result = Mortgages.Calculator(MortgageRepaymentType.Linear, annualRate, months).CalculateFinal(principal, months);

        var scale = principal + interest;
        result.TotalInterest.Nominal.ShouldBeApproximately(interest, scale);
        result.TotalPayments.Nominal.ShouldBeApproximately(principal + interest, scale);
        result.TotalRepayments.Nominal.ShouldBeApproximately(principal, scale);
    }

    [Theory]
    [MemberData(nameof(Loans))]
    public void Nothing_is_owed_after_the_last_payment(decimal principal, decimal annualRate, int months) =>
        Mortgages.Calculator(MortgageRepaymentType.Linear, annualRate, months).CalculateFinal(principal, months)
            .ClosingBalance.Nominal.ShouldBe(0m);

    [Fact]
    public void The_payment_falls_every_month()
    {
        var results = Mortgages.Calculator(MortgageRepaymentType.Linear, 0.048m).CalculatePeriods(250_000m, 360);

        for (var month = 1; month < results.Count; month++)
        {
            results[month].Payment.Nominal.ShouldBeLessThan(results[month - 1].Payment.Nominal);
        }
    }
}
