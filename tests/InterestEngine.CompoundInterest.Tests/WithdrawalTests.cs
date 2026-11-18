namespace InterestEngine.CompoundInterest.Tests;

// A negative contribution is a withdrawal; the plan never takes more than the balance holds.
public class WithdrawalTests
{
    public static TheoryData<decimal, decimal, int, ContributionTiming> RunDowns => Grid.Of(
        [1_000m, 250_000m],
        [0m, 0.004m, 0.05m],
        [1, 12, 30, 360],
        Enum.GetValues<ContributionTiming>());

    public static TheoryData<decimal, decimal, decimal, ContributionTiming> Plans => Grid.Of(
        [0m, 1_000m, 25_000m],
        [-50m, -1_000m, -5_000m],
        [-0.02m, 0m, 0.05m],
        Enum.GetValues<ContributionTiming>());

    [Fact]
    public void A_withdrawal_at_the_start_stops_when_the_money_runs_out()
    {
        var results = Calculators.Calculator(0m, contribution: -400m).CalculatePeriods(1_000m, 5);

        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([600m, 200m, 0m, 0m, 0m]);
        results.Select(r => r.Contribution.Nominal).ShouldBe([-400m, -400m, -200m, 0m, 0m]);
        results.Select(r => r.Shortfall.Nominal).ShouldBe([0m, 0m, 200m, 400m, 400m]);
        results.Select(r => r.TotalAdjustments.Nominal).ShouldBe([-400m, -800m, -1_000m, -1_000m, -1_000m]);
    }

    [Fact]
    public void A_withdrawal_at_the_start_comes_before_that_periods_interest()
    {
        var results = Calculators.Calculator(0.1m, contribution: -600m).CalculatePeriods(1_000m, 2);

        results.Select(r => r.Interest.Nominal).ShouldBe([40m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([440m, 0m]);
        results.Select(r => r.Contribution.Nominal).ShouldBe([-600m, -440m]);
        results.Select(r => r.Shortfall.Nominal).ShouldBe([0m, 160m]);
    }

    [Fact]
    public void A_withdrawal_at_the_end_can_take_that_periods_interest()
    {
        var results = Calculators.Calculator(0.1m, contribution: -600m, timing: ContributionTiming.End)
            .CalculatePeriods(1_000m, 3);

        results.Select(r => r.Interest.Nominal).ShouldBe([100m, 50m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([500m, 0m, 0m]);
        results.Select(r => r.Contribution.Nominal).ShouldBe([-600m, -550m, 0m]);
        results.Select(r => r.Shortfall.Nominal).ShouldBe([0m, 50m, 600m]);
    }

    [Fact]
    public void Monthly_withdrawals_show_when_the_money_runs_out()
    {
        var results = Calculators.Calculator(0m, Period.Month, contribution: -1_000m).CalculatePeriods(11_500m, 14);

        results.Take(11).Select(r => r.ClosingBalance.Nominal)
            .ShouldBe(Enumerable.Range(1, 11).Select(month => 11_500m - month * 1_000m));
        results.Skip(11).Select(r => r.ClosingBalance.Nominal).ShouldBe([0m, 0m, 0m]);
        results.Skip(11).Select(r => r.Contribution.Nominal).ShouldBe([-500m, 0m, 0m]);
        results.Skip(11).Select(r => r.Shortfall.Nominal).ShouldBe([500m, 1_000m, 1_000m]);
    }

    [Fact]
    public void Withdrawing_exactly_the_interest_keeps_the_balance()
    {
        var results = Calculators.Calculator(0.05m, contribution: -500m, timing: ContributionTiming.End)
            .CalculatePeriods(10_000m, 30);

        results.Select(r => r.ClosingBalance.Nominal).ShouldAllBe(balance => balance == 10_000m);
        results.Select(r => r.Shortfall.Nominal).ShouldAllBe(shortfall => shortfall == 0m);
        results[^1].TotalInterest.Nominal.ShouldBe(15_000m);
    }

    [Fact]
    public void Withdrawing_exactly_the_monthly_interest_keeps_the_balance()
    {
        // 6 % a year, nominal, is exactly 0.5 % a month: 50 a month on 10,000.
        var results = Calculators.Calculator(
                0.06m,
                Period.Month,
                contribution: -50m,
                timing: ContributionTiming.End,
                convention: AnnualRateConvention.Nominal)
            .CalculatePeriods(10_000m, 120);

        results.Select(r => r.ClosingBalance.Nominal).ShouldAllBe(balance => balance == 10_000m);
        results[^1].TotalInterest.Nominal.ShouldBe(6_000m);
    }

    [Theory]
    [MemberData(nameof(RunDowns))]
    public void A_withdrawal_sized_to_the_balance_uses_it_up_in_exactly_that_many_periods(
        decimal balance,
        decimal rate,
        int periods,
        ContributionTiming timing)
    {
        var withdrawal = CompoundInterestOracle.Withdrawal(balance, rate, periods, timing);

        var results = Calculators.Calculator(rate, contribution: -withdrawal, timing: timing)
            .CalculatePeriods(balance, periods);

        results[^1].ClosingBalance.Nominal.ShouldBe(0m, 1e-12m);
        results.Take(periods - 1).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(remaining => remaining > 0m);
        results.Select(r => r.Shortfall.Nominal).ShouldAllBe(shortfall => shortfall <= 1e-12m);
        results[^1].TotalAdjustments.Nominal.ShouldBe(-withdrawal * periods, 1e-10m);
    }

    [Theory]
    [MemberData(nameof(Plans))]
    public void The_plan_never_takes_the_balance_below_zero(
        decimal amount,
        decimal withdrawal,
        decimal rate,
        ContributionTiming timing)
    {
        var results = Calculators.Calculator(rate, Period.Month, contribution: withdrawal, timing: timing)
            .CalculatePeriods(amount, 120);

        foreach (var result in results)
        {
            result.ClosingBalance.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.Shortfall.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            (result.Contribution.Nominal - result.Shortfall.Nominal).ShouldBe(withdrawal, 1e-20m);
        }
    }

    [Fact]
    public void Deposits_are_made_in_full_even_on_a_negative_balance()
    {
        var results = Calculators.Calculator(0m, contribution: 100m).CalculatePeriods(-500m, 2);

        results.Select(r => r.Contribution.Nominal).ShouldBe([100m, 100m]);
        results.Select(r => r.Shortfall.Nominal).ShouldBe([0m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([-400m, -300m]);
    }

    [Fact]
    public void Nothing_is_withdrawn_from_a_negative_balance()
    {
        var result = Calculators.Calculator(0m, contribution: -100m).CalculateFinal(-500m, 1);

        result.Contribution.Nominal.ShouldBe(0m);
        result.Shortfall.Nominal.ShouldBe(100m);
        result.ClosingBalance.Nominal.ShouldBe(-500m);
    }

    [Fact]
    public void A_deposit_passed_in_can_be_withdrawn_in_the_same_period()
    {
        var simulation = Calculators.Calculator(0m, contribution: -300m).StartSimulation(0m);

        simulation.Adjust(150m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = 50m });

        result.Contribution.Nominal.ShouldBe(-200m);
        result.Shortfall.Nominal.ShouldBe(100m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_deposit_passed_in_at_the_end_counts_for_a_withdrawal_at_the_end()
    {
        // 100 earns 10 % interest, then 90 comes in: 200 can be withdrawn.
        var result = Calculators.Calculator(0.1m, contribution: -300m, timing: ContributionTiming.End)
            .StartSimulation(100m)
            .Next(new PeriodInput { AdjustmentAtEnd = 90m });

        result.Contribution.Nominal.ShouldBe(-200m);
        result.Shortfall.Nominal.ShouldBe(100m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_withdrawal_at_the_start_cannot_take_what_only_comes_in_at_the_end()
    {
        var result = Calculators.Calculator(0m, contribution: -300m)
            .StartSimulation(100m)
            .Next(new PeriodInput { AdjustmentAtEnd = 500m });

        result.Contribution.Nominal.ShouldBe(-100m);
        result.Shortfall.Nominal.ShouldBe(200m);
        result.ClosingBalance.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void A_withdrawal_passed_in_goes_first()
    {
        var result = Calculators.Calculator(0m, contribution: -50m)
            .StartSimulation(100m)
            .Next(new PeriodInput { AdjustmentAtStart = -80m });

        result.Contribution.Nominal.ShouldBe(-20m);
        result.Shortfall.Nominal.ShouldBe(30m);
        result.Adjustment.Nominal.ShouldBe(-100m);
        result.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_withdrawal_passed_in_is_made_in_full_even_beyond_the_balance()
    {
        var result = Calculators.Calculator(0m, contribution: -50m)
            .StartSimulation(100m)
            .Next(new PeriodInput { AdjustmentAtStart = -150m });

        result.Contribution.Nominal.ShouldBe(0m);
        result.Shortfall.Nominal.ShouldBe(50m);
        result.ClosingBalance.Nominal.ShouldBe(-50m);
    }

    [Fact]
    public void The_shortfall_is_deflated_by_the_price_index_when_the_withdrawal_was_due()
    {
        // With 10 % inflation the price index is 1 at the start of period 1, and 1.1 at its end and at the start of
        // period 2.
        var atStart = Calculators.Calculator(0m, contribution: -110m, annualInflationRate: 0.1m)
            .CalculatePeriods(0m, 2);
        var atEnd = Calculators.Calculator(
                0m,
                contribution: -110m,
                timing: ContributionTiming.End,
                annualInflationRate: 0.1m)
            .CalculateFinal(0m, 1);

        atStart.Select(r => r.Shortfall).ShouldBe([new Amount(110m, 110m), new Amount(110m, 100m)]);
        atEnd.Shortfall.ShouldBe(new Amount(110m, 100m));
    }
}
