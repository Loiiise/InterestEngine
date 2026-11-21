namespace InterestEngine.Loan.Tests;

// Adjustments passed in are made in full: negative ones are extra repayments, positive ones extra borrowing. The
// payments after them are worked out from the new debt, so the term keeps its end and a fixed payment its amount.
// Monthly loans here use the nominal convention: 12 % a year is exactly 1 % a month.
public class ExtraRepaymentTests
{
    [Fact]
    public void An_extra_repayment_lowers_the_annuity_payment_and_keeps_the_end_of_the_term()
    {
        var simulation = Loans.Monthly(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 24).StartSimulation(12_000m);
        simulation.Run(6);

        simulation.Adjust(-3_000m);
        var results = simulation.Run(18);

        var debt = LoanOracle.AnnuityDebt(12_000m, 0.01m, 24, 6) - 3_000m;
        var payment = Oracle.AnnuityPayment(debt, 0.01m, 18);
        foreach (var result in results.Skip(6))
        {
            result.Payment.Nominal.ShouldBeApproximately(payment);
        }

        results[6].Adjustment.Nominal.ShouldBeApproximately(-3_000m - payment, 12_000m);
        results[22].ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        results[23].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void An_extra_repayment_lowers_the_linear_repayment_and_keeps_the_end_of_the_term()
    {
        // 600 is left after 6 months; repaying 300 more leaves 300 for the last 6 months: 50 a month.
        var simulation = Loans.Monthly(LoanRepaymentType.Linear, 0.12m, termInPeriods: 12).StartSimulation(1_200m);
        simulation.Run(6);

        simulation.Adjust(-300m);
        var results = simulation.Run(6);

        results.Skip(6).Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 50m);
        results.Skip(6).Select(r => r.Interest.Nominal).ShouldBe([3m, 2.5m, 2m, 1.5m, 1m, 0.5m]);
        results[6].Adjustment.Nominal.ShouldBe(-353m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
        results[^1].TotalRepayments.Nominal.ShouldBe(900m);
        results[^1].TotalAdjustments.Nominal.ShouldBe(-300m - results[^1].TotalPayments.Nominal);
    }

    [Fact]
    public void An_extra_repayment_lowers_the_interest_of_an_interest_only_loan()
    {
        var simulation = Loans.Monthly(LoanRepaymentType.InterestOnly, 0.12m, termInPeriods: 12).StartSimulation(1_200m);
        simulation.Run(2);

        simulation.Adjust(-200m);
        var results = simulation.Run(10);

        results.Skip(2).Take(9).Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 10m);
        results[^1].Payment.Nominal.ShouldBe(1_010m);
        results[^1].Repayment.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void An_extra_repayment_keeps_a_fixed_payment_and_ends_the_loan_sooner()
    {
        // 800 is owed after a year; repaying 300 more leaves 500, which two more years pay off instead of four.
        var simulation = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, payment: 300m).StartSimulation(1_000m);
        simulation.Run(1);

        simulation.Adjust(-300m);
        var results = simulation.Run(3);

        results.Select(r => r.Payment.Nominal).ShouldBe([300m, 300m, 275m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([800m, 250m, 0m, 0m]);
        results[1].Adjustment.Nominal.ShouldBe(-600m);
    }

    [Fact]
    public void An_extra_repayment_at_the_end_of_a_period_counts_from_the_next_period()
    {
        var calculator = Loans.Monthly(LoanRepaymentType.Linear, 0.12m, termInPeriods: 12);
        var inputs = Enumerable.Range(1, 7)
            .Select(month => new PeriodInput { AdjustmentAtEnd = month == 6 ? -300m : 0m })
            .ToList();

        var results = calculator.CalculatePeriods(1_200m, inputs);

        results[5].Interest.Nominal.ShouldBe(7m);
        results[5].Payment.Nominal.ShouldBe(107m);
        results[5].Adjustment.Nominal.ShouldBe(-407m);
        results[5].ClosingBalance.Nominal.ShouldBe(300m);
        results[6].Interest.Nominal.ShouldBe(3m);
        results[6].Repayment.Nominal.ShouldBe(50m);
    }

    [Fact]
    public void Extra_borrowing_raises_the_payments()
    {
        var simulation = Loans.Monthly(LoanRepaymentType.Linear, 0.12m, termInPeriods: 12).StartSimulation(1_200m);
        simulation.Run(6);

        simulation.Adjust(600m);
        var results = simulation.Run(6);

        results.Skip(6).Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 200m);
        results[6].Interest.Nominal.ShouldBe(12m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Adjustments_passed_in_add_up()
    {
        var simulation = Loans.Monthly(LoanRepaymentType.Linear, 0.12m, termInPeriods: 12).StartSimulation(1_200m);

        simulation.Adjust(-100m);
        simulation.Adjust(-200m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = -300m });

        result.Interest.Nominal.ShouldBe(6m);
        result.Repayment.Nominal.ShouldBe(50m);
        result.Adjustment.Nominal.ShouldBe(-656m);
    }

    [Fact]
    public void Repaying_everything_still_owed_ends_the_loan()
    {
        var simulation = Loans.Monthly(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 24).StartSimulation(12_000m);
        var owed = simulation.Run(6)[^1].ClosingBalance.Nominal;

        simulation.Adjust(-owed);
        var results = simulation.Run(18);

        results[6].Adjustment.Nominal.ShouldBe(-owed);
        results.Skip(6).Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 0m);
        results.Skip(6).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == 0m);
    }

    [Fact]
    public void Repaying_more_than_is_owed_leaves_the_loan_overpaid_without_payments()
    {
        // At 0 % the amount overpaid earns nothing.
        var simulation = Loans.Monthly(LoanRepaymentType.Linear, 0m, termInPeriods: 10).StartSimulation(1_000m);

        simulation.Adjust(-1_500m);
        var results = simulation.Run(12);

        results.Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 0m);
        results.Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == -500m);
    }
}
