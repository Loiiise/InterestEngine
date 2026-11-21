namespace InterestEngine.Loan.Tests;

// Monthly loans here use the nominal convention: 1.2 %, 6 % and 12 % a year are exactly 0.1 %, 0.5 % and 1 % a month.
public class InterestOnlyTests
{
    public static TheoryData<decimal, int> Schedules => Grid.Of([0m, 0.012m, 0.06m, 0.12m], [1, 12, 60]);

    [Fact]
    public void Pays_only_the_interest_until_the_last_year()
    {
        var results = Loans.Yearly(LoanRepaymentType.InterestOnly, 0.1m, termInPeriods: 3).CalculatePeriods(1_000m, 3);

        results.Select(r => r.Payment.Nominal).ShouldBe([100m, 100m, 1_100m]);
        results.Select(r => r.Repayment.Nominal).ShouldBe([0m, 0m, 1_000m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_000m, 1_000m, 0m]);
    }

    [Theory]
    [MemberData(nameof(Schedules))]
    public void The_debt_stays_the_amount_borrowed_until_the_last_month(decimal annualRate, int months)
    {
        var results = Loans.Monthly(LoanRepaymentType.InterestOnly, annualRate, months).CalculatePeriods(10_000m, months);

        results.Take(months - 1).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == 10_000m);
        results[^1].Repayment.Nominal.ShouldBe(10_000m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(Schedules))]
    public void The_interest_is_the_rate_on_the_amount_borrowed_over_the_whole_term(decimal annualRate, int months)
    {
        var result = Loans.Monthly(LoanRepaymentType.InterestOnly, annualRate, months).CalculateFinal(10_000m, months);

        result.TotalInterest.Nominal.ShouldBe(10_000m * annualRate / 12m * months);
        result.TotalPayments.Nominal.ShouldBe(10_000m + result.TotalInterest.Nominal);
    }

    [Fact]
    public void A_rate_below_0_percent_pays_nothing_and_lowers_the_debt()
    {
        // -12 % a year, nominal, is -1 % a month.
        var results = Loans.Monthly(LoanRepaymentType.InterestOnly, -0.12m, termInPeriods: 12).CalculatePeriods(1_000m, 2);

        results[0].Payment.Nominal.ShouldBe(0m);
        results[0].Interest.Nominal.ShouldBe(-10m);
        results[0].ClosingBalance.Nominal.ShouldBe(990m);
        results[1].Interest.Nominal.ShouldBe(-9.9m);
    }
}
