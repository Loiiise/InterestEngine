namespace InterestEngine.Loan.Tests;

// A fixed payment every period until the debt is paid off; with a term, a balloon payment (slottermijn) at its end.
// Yearly loans charge their annual rate as it is: 1,000 at 10 % paying 300 a year owes 800, 580, 338 and 71.8, and pays
// the last 78.98 in year 5.
public class FixedPaymentTests
{
    public static TheoryData<decimal, decimal, decimal> PaidOff => new()
    {
        { 10_000m, 0.12m, 500m },
        { 10_000m, 0m, 750m },
        { 23_456.78m, 0.06m, 1_000m },
        { 5_000m, 0.24m, 120m },
    };

    [Fact]
    public void Pays_the_fixed_payment_until_the_debt_is_paid_off()
    {
        var results = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, payment: 300m).CalculatePeriods(1_000m, 6);

        results.Select(r => r.Interest.Nominal).ShouldBe([100m, 80m, 58m, 33.8m, 7.18m, 0m]);
        results.Select(r => r.Payment.Nominal).ShouldBe([300m, 300m, 300m, 300m, 78.98m, 0m]);
        results.Select(r => r.Repayment.Nominal).ShouldBe([200m, 220m, 242m, 266.2m, 71.8m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([800m, 580m, 338m, 71.8m, 0m, 0m]);
        results[^1].TotalPayments.Nominal.ShouldBe(1_278.98m);
        results[^1].TotalInterest.Nominal.ShouldBe(278.98m);
        results[^1].TotalRepayments.Nominal.ShouldBe(1_000m);
    }

    [Theory]
    [MemberData(nameof(PaidOff))]
    public void The_debt_decides_the_number_of_payments_and_the_last_one(
        decimal principal,
        decimal annualRate,
        decimal payment)
    {
        // Monthly at a nominal rate.
        var rate = annualRate / 12m;
        var payments = LoanOracle.PaymentsToPayOff(principal, rate, payment);

        var results = Loans.Monthly(LoanRepaymentType.FixedPayment, annualRate, payment: payment)
            .CalculatePeriods(principal, payments + 2);

        results.Take(payments - 1).Select(r => r.Payment.Nominal).ShouldAllBe(paid => paid == payment);
        results[payments - 2].ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        results[payments - 1].Payment.Nominal.ShouldBeApproximately(
            LoanOracle.LastPayment(principal, rate, payment),
            principal);
        results[payments - 1].ClosingBalance.Nominal.ShouldBe(0m);
        results.Skip(payments).Select(r => r.Payment.Nominal).ShouldAllBe(paid => paid == 0m);
    }

    [Fact]
    public void Without_a_term_the_loan_runs_until_it_is_paid_off()
    {
        var results = Loans.Monthly(LoanRepaymentType.FixedPayment, 0m, payment: 100m).CalculatePeriods(12_000m, 121);

        results.Take(120).Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 100m);
        results[118].ClosingBalance.Nominal.ShouldBe(100m);
        results[119].ClosingBalance.Nominal.ShouldBe(0m);
        results[120].Payment.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_payment_below_the_interest_lets_the_debt_grow()
    {
        var results = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, payment: 50m).CalculatePeriods(1_000m, 3);

        results.Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 50m);
        results.Select(r => r.Repayment.Nominal).ShouldBe([-50m, -55m, -60.5m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_050m, 1_105m, 1_165.5m]);
    }

    [Fact]
    public void A_payment_of_the_interest_keeps_the_debt()
    {
        var results = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, payment: 100m).CalculatePeriods(1_000m, 5);

        results.Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 0m);
        results.Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == 1_000m);
    }

    [Fact]
    public void A_term_ends_with_a_balloon_payment_of_everything_still_owed()
    {
        var results = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, termInPeriods: 3, payment: 300m)
            .CalculatePeriods(1_000m, 4);

        results.Select(r => r.Payment.Nominal).ShouldBe([300m, 300m, 638m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([800m, 580m, 0m, 0m]);
        results[2].Repayment.Nominal.ShouldBe(580m);
    }

    [Fact]
    public void A_loan_paid_off_before_the_end_of_its_term_stops_paying()
    {
        var results = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, termInPeriods: 10, payment: 300m)
            .CalculatePeriods(1_000m, 10);

        results.Select(r => r.Payment.Nominal).ShouldBe([300m, 300m, 300m, 300m, 78.98m, 0m, 0m, 0m, 0m, 0m]);
        results.Skip(4).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == 0m);
    }

    [Fact]
    public void A_payment_above_what_is_owed_pays_off_the_debt_at_once()
    {
        var result = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, payment: 5_000m).CalculateFinal(1_000m, 1);

        result.Payment.Nominal.ShouldBe(1_100m);
        result.Repayment.Nominal.ShouldBe(1_000m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }
}
