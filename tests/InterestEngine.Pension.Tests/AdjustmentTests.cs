namespace InterestEngine.Pension.Tests;

// Adjustments passed in go to both routes, in full, on top of the contributions and payouts. The payouts after them are
// recalculated over the payout years left, so the payout years keep their end.
public class AdjustmentTests
{
    [Fact]
    public void Adjustments_passed_in_come_on_top_of_the_contribution()
    {
        var simulation = Pensions.Calculator(0.1m, accumulationYears: 3, payoutYears: 1, contribution: 100m)
            .StartSimulation(1_000m);

        simulation.Adjust(50m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = 25m, AdjustmentAtEnd = -10m });

        result.Contribution.Nominal.ShouldBe(100m);
        result.TotalContributions.Nominal.ShouldBe(100m);
        result.Adjustment.Nominal.ShouldBe(165m);
        result.Interest.Nominal.ShouldBe(117.5m);
        result.ClosingBalance.Nominal.ShouldBe(1_282.5m);
    }

    [Fact]
    public void Adjustments_passed_in_go_to_both_routes_in_full()
    {
        var simulation = Pensions.Calculator(0.1m, accumulationYears: 1, payoutYears: 2, contribution: 100m)
            .StartSimulation(1_000m);

        simulation.Adjust(-500m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtEnd = 50m });

        PotPeriodResult[] routes = [Pensions.PensionPot(result), result.Alternative];
        foreach (var route in routes)
        {
            route.Adjustment.Nominal.ShouldBe(-350m);
            route.Interest.Nominal.ShouldBe(60m);
            route.ClosingBalance.Nominal.ShouldBe(710m);
        }
    }

    [Fact]
    public void Adjustments_passed_in_add_up()
    {
        var simulation = Pensions.Calculator(0.1m, accumulationYears: 1, payoutYears: 1).StartSimulation(1_000m);

        simulation.Adjust(100m);
        simulation.Adjust(200m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = 300m });

        result.Adjustment.Nominal.ShouldBe(600m);
        result.Interest.Nominal.ShouldBe(160m);
        result.ClosingBalance.Nominal.ShouldBe(1_760m);
    }

    [Fact]
    public void A_withdrawal_during_the_accumulation_years_leaves_the_contributions_as_they_are()
    {
        var simulation = Pensions.Calculator(0.1m, accumulationYears: 3, payoutYears: 1, contribution: 100m)
            .StartSimulation(1_000m);
        simulation.Run(1);

        simulation.Adjust(-500m);
        var results = simulation.Run(2);

        results.Select(r => r.Contribution.Nominal).ShouldBe([100m, 100m, 100m]);
        results[1].Adjustment.Nominal.ShouldBe(-400m);
        results[1].ClosingBalance.Nominal.ShouldBe(891m);
    }

    [Fact]
    public void A_withdrawal_lowers_the_payouts_and_keeps_the_end_of_the_payout_years()
    {
        var simulation = Pensions.Calculator(0.1m, accumulationYears: 0, payoutYears: 10).StartSimulation(10_000m);
        simulation.Run(4);

        simulation.Adjust(-1_000m);
        var results = simulation.Run(6);

        var pot = PensionOracle.PotAfterPayouts(10_000m, 0.1m, 10, 4) - 1_000m;
        var payout = Oracle.AnnuityPayment(pot, 0.1m, 6);
        foreach (var result in results.Skip(4))
        {
            result.Payout.Nominal.ShouldBeApproximately(payout);
        }

        results[3].Payout.Nominal.ShouldBeGreaterThan(payout);
        results[4].Adjustment.Nominal.ShouldBeApproximately(-1_000m - payout, 10_000m);
        results[8].ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        results[9].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_deposit_during_the_payout_years_raises_the_payouts()
    {
        var simulation = Pensions.Calculator(0m, accumulationYears: 0, payoutYears: 4).StartSimulation(1_200m);
        simulation.Run(2);

        simulation.Adjust(600m);
        var results = simulation.Run(2);

        results.Select(r => r.Payout.Nominal).ShouldBe([300m, 300m, 600m, 600m]);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void An_adjustment_at_the_end_of_a_year_counts_from_the_next_year()
    {
        var calculator = Pensions.Calculator(0m, accumulationYears: 0, payoutYears: 4);
        var inputs = Enumerable.Range(1, 4)
            .Select(year => new PeriodInput { AdjustmentAtEnd = year == 2 ? -300m : 0m })
            .ToList();

        var results = calculator.CalculatePeriods(1_200m, inputs);

        results.Select(r => r.Payout.Nominal).ShouldBe([300m, 300m, 150m, 150m]);
        results[1].Adjustment.Nominal.ShouldBe(-600m);
        results[1].ClosingBalance.Nominal.ShouldBe(300m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }
}
