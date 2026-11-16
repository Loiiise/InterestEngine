namespace InterestEngine.Core.Tests;

// 10 % interest on round numbers keeps every expected value exact.
public class AdjustmentTests
{
    private static IInterestSimulation<PeriodResult> Start() => Engines.Standard(0.1m).StartSimulation(1_000m);

    [Fact]
    public void Adjust_between_periods_is_applied_before_the_next_periods_interest()
    {
        var simulation = Start();
        simulation.Next();

        simulation.Adjust(100m);
        var result = simulation.Next();

        result.OpeningBalance.Nominal.ShouldBe(1_100m);
        result.Adjustment.Nominal.ShouldBe(100m);
        result.Interest.Nominal.ShouldBe(120m);
        result.ClosingBalance.Nominal.ShouldBe(1_320m);
    }

    [Fact]
    public void Adjust_before_the_first_period_is_applied_to_the_first_period()
    {
        var simulation = Start();

        simulation.Adjust(500m);
        var result = simulation.Next();

        result.OpeningBalance.Nominal.ShouldBe(1_000m);
        result.Adjustment.Nominal.ShouldBe(500m);
        result.Interest.Nominal.ShouldBe(150m);
        result.ClosingBalance.Nominal.ShouldBe(1_650m);
    }

    [Fact]
    public void Adjust_calls_add_up()
    {
        var simulation = Start();
        simulation.Next();

        simulation.Adjust(50m);
        simulation.Adjust(-20m);
        var result = simulation.Next();

        result.Adjustment.Nominal.ShouldBe(30m);
        result.Interest.Nominal.ShouldBe(113m);
        result.ClosingBalance.Nominal.ShouldBe(1_243m);
    }

    [Fact]
    public void Adjust_only_affects_the_next_period()
    {
        var simulation = Start();

        simulation.Adjust(100m);
        simulation.Next();
        var result = simulation.Next();

        result.Adjustment.Nominal.ShouldBe(0m);
        result.OpeningBalance.Nominal.ShouldBe(1_210m);
        result.ClosingBalance.Nominal.ShouldBe(1_331m);
    }

    [Fact]
    public void A_withdrawal_reduces_the_balance_before_interest()
    {
        var simulation = Start();

        simulation.Adjust(-400m);
        var result = simulation.Next();

        result.Adjustment.Nominal.ShouldBe(-400m);
        result.Interest.Nominal.ShouldBe(60m);
        result.ClosingBalance.Nominal.ShouldBe(660m);
    }

    [Fact]
    public void AdjustmentAtStart_is_applied_before_interest()
    {
        var result = Start().Next(new PeriodInput { AdjustmentAtStart = 100m });

        result.Adjustment.Nominal.ShouldBe(100m);
        result.Interest.Nominal.ShouldBe(110m);
        result.ClosingBalance.Nominal.ShouldBe(1_210m);
    }

    [Fact]
    public void AdjustmentAtEnd_is_applied_after_interest()
    {
        var result = Start().Next(new PeriodInput { AdjustmentAtEnd = -100m });

        result.Adjustment.Nominal.ShouldBe(-100m);
        result.Interest.Nominal.ShouldBe(100m);
        result.ClosingBalance.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void Adjustments_at_the_start_and_the_end_combine()
    {
        var result = Start().Next(new PeriodInput { AdjustmentAtStart = 200m, AdjustmentAtEnd = -50m });

        result.Adjustment.Nominal.ShouldBe(150m);
        result.Interest.Nominal.ShouldBe(120m);
        result.ClosingBalance.Nominal.ShouldBe(1_270m);
    }

    [Fact]
    public void Adjust_and_AdjustmentAtStart_add_up()
    {
        var simulation = Start();

        simulation.Adjust(100m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = 50m });

        result.Adjustment.Nominal.ShouldBe(150m);
        result.Interest.Nominal.ShouldBe(115m);
        result.ClosingBalance.Nominal.ShouldBe(1_265m);
    }

    [Fact]
    public void TotalAdjustments_add_up_over_the_periods()
    {
        var results = Engines.Standard(0.1m).CalculatePeriods(1_000m,
        [
            new PeriodInput { AdjustmentAtStart = 100m },
            new PeriodInput { AdjustmentAtEnd = -30m },
            new PeriodInput(),
        ]);

        results.Select(r => r.TotalAdjustments.Nominal).ShouldBe([100m, 70m, 70m]);
    }

    [Fact]
    public void Real_adjustments_are_deflated_at_the_moment_they_occur()
    {
        // With 10 % inflation the price index is 1.1 at the start of period 2 and 1.21 at its end.
        var simulation = Engines.Standard(0m, inflationRate: 0.1m).StartSimulation(1_000m);
        simulation.Next();

        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = 110m, AdjustmentAtEnd = 121m });

        result.Adjustment.ShouldBe(new Amount(231m, 200m));
        result.ClosingBalance.ShouldBe(new Amount(1_231m, 1_231m / 1.21m));
    }
}
