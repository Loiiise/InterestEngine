namespace InterestEngine.Mortgage.Tests;

// Adjustments passed in go to the main part, in full: negative ones are extra repayments, positive ones extra
// borrowing. The payments after them are recalculated, and the term keeps its end.
public class ExtraRepaymentTests
{
    [Fact]
    public void An_extra_repayment_lowers_the_annuity_payment_and_keeps_the_end_of_the_term()
    {
        var simulation = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.12m, termInMonths: 24).StartSimulation(12_000m);
        simulation.Run(6);

        simulation.Adjust(-3_000m);
        var results = simulation.Run(18);

        var debt = MortgageOracle.AnnuityDebt(12_000m, 0.01m, 24, 6) - 3_000m;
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
        var simulation = Mortgages.Calculator(MortgageRepaymentType.Linear, 0.12m, termInMonths: 12).StartSimulation(1_200m);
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
    public void An_extra_repayment_lowers_the_interest_of_an_interest_only_part()
    {
        var simulation = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 12)
            .StartSimulation(1_200m);
        simulation.Run(2);

        simulation.Adjust(-200m);
        var results = simulation.Run(10);

        results.Skip(2).Take(9).Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 10m);
        results[^1].Payment.Nominal.ShouldBe(1_010m);
        results[^1].Repayment.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void An_extra_repayment_at_the_end_of_a_month_counts_from_the_next_month()
    {
        var calculator = Mortgages.Calculator(MortgageRepaymentType.Linear, 0.12m, termInMonths: 12);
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
        var simulation = Mortgages.Calculator(MortgageRepaymentType.Linear, 0.12m, termInMonths: 12).StartSimulation(1_200m);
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
        var simulation = Mortgages.Calculator(MortgageRepaymentType.Linear, 0.12m, termInMonths: 12).StartSimulation(1_200m);

        simulation.Adjust(-100m);
        simulation.Adjust(-200m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = -300m });

        result.Interest.Nominal.ShouldBe(6m);
        result.Repayment.Nominal.ShouldBe(50m);
        result.Adjustment.Nominal.ShouldBe(-656m);
    }

    [Fact]
    public void Adjustments_passed_in_go_to_the_main_part()
    {
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.Linear,
            0.12m,
            termInMonths: 12,
            additionalParts: [Mortgages.Part(1_200m, MortgageRepaymentType.Linear, 0.12m, termInMonths: 12)]);
        var simulation = calculator.StartSimulation(2_400m);

        simulation.Adjust(-600m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtEnd = -100m });

        result.Parts[0].Adjustment.Nominal.ShouldBe(-756m);
        result.Parts[0].ClosingBalance.Nominal.ShouldBe(450m);
        result.Parts[1].Adjustment.Nominal.ShouldBe(-112m);
        result.Parts[1].ClosingBalance.Nominal.ShouldBe(1_100m);
        result.Adjustment.Nominal.ShouldBe(-868m);
    }

    [Fact]
    public void Repaying_more_than_is_owed_leaves_the_main_part_overpaid_without_payments()
    {
        // At 0 % the amount overpaid earns nothing.
        var simulation = Mortgages.Calculator(MortgageRepaymentType.Linear, 0m, termInMonths: 10).StartSimulation(1_000m);

        simulation.Adjust(-1_500m);
        var results = simulation.Run(12);

        results.Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 0m);
        results.Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == -500m);
    }

    [Fact]
    public void Borrowing_after_the_term_is_repaid_in_the_same_month()
    {
        var simulation = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 12)
            .StartSimulation(1_000m);
        simulation.Run(12);

        simulation.Adjust(500m);
        var result = simulation.Next();

        result.Interest.Nominal.ShouldBe(5m);
        result.Payment.Nominal.ShouldBe(505m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }
}
