namespace InterestEngine.Loan.Tests;

// What every repayment type has in common at the end of its term, and after it. A fixed payment of 100 a month is the
// payment the tests give a fixed-payment loan.
public class TermTests
{
    public static TheoryData<LoanRepaymentType> RepaymentTypes => [.. Enum.GetValues<LoanRepaymentType>()];

    public static TheoryData<LoanRepaymentType, decimal> Repayments => Grid.Of(
        Enum.GetValues<LoanRepaymentType>(),
        [0m, 0.012m, 0.12m]);

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void A_term_of_one_period_repays_everything_with_its_interest(LoanRepaymentType repaymentType)
    {
        var result = Loans.Monthly(repaymentType, 0.12m, termInPeriods: 1, payment: Loans.PaymentFor(repaymentType, 100m))
            .CalculateFinal(1_000m, 1);

        result.Payment.Nominal.ShouldBe(1_010m);
        result.Repayment.Nominal.ShouldBe(1_000m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(Repayments))]
    public void Every_repayment_type_repays_the_amount_borrowed_in_its_term(
        LoanRepaymentType repaymentType,
        decimal annualRate)
    {
        var results = Loans.Monthly(repaymentType, annualRate, termInPeriods: 120, payment: Loans.PaymentFor(repaymentType, 100m))
            .CalculatePeriods(15_000m, 120);

        results.Take(119).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt > 0m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
        results[^1].TotalRepayments.Nominal.ShouldBeApproximately(15_000m);
        results[^1].TotalPayments.Nominal.ShouldBeApproximately(15_000m + results[^1].TotalInterest.Nominal);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Periods_after_the_term_owe_and_pay_nothing(LoanRepaymentType repaymentType)
    {
        var results = Loans.Monthly(repaymentType, 0.12m, termInPeriods: 12, payment: Loans.PaymentFor(repaymentType, 100m))
            .CalculatePeriods(1_200m, 24);

        foreach (var result in results.Skip(12))
        {
            result.Payment.ShouldBe(new Amount(0m, 0m));
            result.Repayment.ShouldBe(new Amount(0m, 0m));
            result.Interest.ShouldBe(new Amount(0m, 0m));
            result.ClosingBalance.ShouldBe(new Amount(0m, 0m));
        }

        results[^1].TotalPayments.ShouldBe(results[11].TotalPayments);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Borrowing_after_the_term_is_repaid_in_the_same_period(LoanRepaymentType repaymentType)
    {
        var simulation = Loans.Monthly(repaymentType, 0.12m, termInPeriods: 12, payment: Loans.PaymentFor(repaymentType, 100m))
            .StartSimulation(1_200m);
        simulation.Run(14);

        simulation.Adjust(1_000m);
        var result = simulation.Next();

        result.Payment.Nominal.ShouldBe(1_010m);
        result.Adjustment.Nominal.ShouldBe(-10m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Part_of_the_term_leaves_the_rest_of_the_amount_borrowed_owed(LoanRepaymentType repaymentType)
    {
        var result = Loans.Monthly(repaymentType, 0.06m, termInPeriods: 120, payment: Loans.PaymentFor(repaymentType, 200m))
            .CalculateFinal(15_000m, 60);

        result.ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        (result.TotalRepayments.Nominal + result.ClosingBalance.Nominal).ShouldBeApproximately(15_000m);
    }

    [Fact]
    public void A_yearly_term_counts_years()
    {
        var results = Loans.Yearly(LoanRepaymentType.Annuity, 0.1m, termInPeriods: 3).CalculatePeriods(1_000m, 4);

        results[1].ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        results[2].ClosingBalance.Nominal.ShouldBe(0m);
        results[3].Payment.Nominal.ShouldBe(0m);
    }
}
