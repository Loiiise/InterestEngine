namespace InterestEngine.CompoundInterest.Tests;

// 10 % interest on round numbers keeps the hand-checked values exact. Monthly runs that are checked against a formula
// use a nominal annual rate, so the monthly rate is exact too.
public class ContributionTests
{
    public static TheoryData<decimal, decimal, decimal, int> Annuities => Grid.Of(
        [0m, 1_000m],
        [100m, 250.5m],
        [0m, 0.004m, 0.05m],
        [1, 12, 60]);

    public static TheoryData<decimal, int, ContributionTiming> MonthlyAnnuities => Grid.Of(
        [0m, 0.048m, 0.12m],
        [1, 12, 360],
        Enum.GetValues<ContributionTiming>());

    public static TheoryData<decimal, decimal, int, ContributionTiming> GrowingAnnuities => Grid.Of(
        [0m, 0.03m, 0.07m],
        [0.02m, 0.07m, -0.05m],
        [1, 10, 40],
        Enum.GetValues<ContributionTiming>());

    public static TheoryData<int, ContributionTiming> MonthlyGrowth => Grid.Of(
        [1, 12, 13, 60, 121],
        Enum.GetValues<ContributionTiming>());

    [Fact]
    public void A_contribution_at_the_start_earns_interest_in_its_own_period()
    {
        var results = Calculators.Calculator(0.1m, contribution: 100m).CalculatePeriods(1_000m, 3);

        results.Select(r => r.Contribution.Nominal).ShouldBe([100m, 100m, 100m]);
        results.Select(r => r.Adjustment.Nominal).ShouldBe([100m, 100m, 100m]);
        results.Select(r => r.Interest.Nominal).ShouldBe([110m, 131m, 154.1m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_210m, 1_441m, 1_695.1m]);
        results.Select(r => r.TotalAdjustments.Nominal).ShouldBe([100m, 200m, 300m]);
    }

    [Fact]
    public void A_contribution_at_the_end_earns_interest_from_the_next_period()
    {
        var results = Calculators.Calculator(0.1m, contribution: 100m, timing: ContributionTiming.End)
            .CalculatePeriods(1_000m, 3);

        results.Select(r => r.Contribution.Nominal).ShouldBe([100m, 100m, 100m]);
        results.Select(r => r.Interest.Nominal).ShouldBe([100m, 120m, 142m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_200m, 1_420m, 1_662m]);
    }

    [Fact]
    public void Without_a_timing_contributions_are_made_at_the_start()
    {
        var options = new CompoundInterestOptions
        {
            Period = Period.Year,
            AnnualInterestRate = Rate.Fixed(0.1m),
            Contribution = 100m,
        };

        new CompoundInterestCalculator(options).CalculateFinal(1_000m, 1).ClosingBalance.Nominal.ShouldBe(1_210m);
    }

    [Fact]
    public void Without_a_contribution_the_balance_only_compounds()
    {
        var results = Calculators.Calculator(0.05m).CalculatePeriods(1_000m, 3);

        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_050m, 1_102.5m, 1_157.625m]);
        foreach (var result in results)
        {
            result.Contribution.ShouldBe(new Amount(0m, 0m));
            result.Shortfall.ShouldBe(new Amount(0m, 0m));
            result.Adjustment.ShouldBe(new Amount(0m, 0m));
        }
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Contributions_at_the_start_grow_like_an_annuity_due(
        decimal amount,
        decimal contribution,
        decimal rate,
        int periods)
    {
        var result = Calculators.Calculator(rate, contribution: contribution).CalculateFinal(amount, periods);

        AssertGrew(
            result,
            amount,
            contribution * periods,
            Oracle.Compound(amount, rate, periods),
            Oracle.DepositsAtStart(contribution, rate, periods));
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Contributions_at_the_end_grow_like_an_ordinary_annuity(
        decimal amount,
        decimal contribution,
        decimal rate,
        int periods)
    {
        var result = Calculators.Calculator(rate, contribution: contribution, timing: ContributionTiming.End)
            .CalculateFinal(amount, periods);

        AssertGrew(
            result,
            amount,
            contribution * periods,
            Oracle.Compound(amount, rate, periods),
            Oracle.DepositsAtEnd(contribution, rate, periods));
    }

    [Theory]
    [MemberData(nameof(MonthlyAnnuities))]
    public void Monthly_contributions_grow_with_the_monthly_rate(
        decimal annualRate,
        int months,
        ContributionTiming timing)
    {
        var monthlyRate = annualRate / 12m;

        var result = Calculators.Calculator(
                annualRate,
                Period.Month,
                contribution: 100m,
                timing: timing,
                convention: AnnualRateConvention.Nominal)
            .CalculateFinal(1_000m, months);

        var contributions = timing == ContributionTiming.Start
            ? Oracle.DepositsAtStart(100m, monthlyRate, months)
            : Oracle.DepositsAtEnd(100m, monthlyRate, months);
        AssertGrew(result, 1_000m, 100m * months, Oracle.Compound(1_000m, monthlyRate, months), contributions);
    }

    [Fact]
    public void A_contribution_at_the_start_is_deflated_by_the_price_index_at_the_start()
    {
        // With 10 % inflation the price index is 1 at the start of period 1 and 1.1 at the start of period 2.
        var results = Calculators.Calculator(0m, contribution: 110m, annualInflationRate: 0.1m).CalculatePeriods(0m, 2);

        results.Select(r => r.Contribution).ShouldBe([new Amount(110m, 110m), new Amount(110m, 100m)]);
    }

    [Fact]
    public void A_contribution_at_the_end_is_deflated_by_the_price_index_at_the_end()
    {
        // With 10 % inflation the price index is 1.1 at the end of period 1 and 1.21 at the end of period 2.
        var results = Calculators.Calculator(
                0m,
                contribution: 110m,
                timing: ContributionTiming.End,
                annualInflationRate: 0.1m)
            .CalculatePeriods(0m, 2);

        results.Select(r => r.Contribution).ShouldBe([new Amount(110m, 100m), new Amount(110m, 110m / 1.21m)]);
    }

    [Fact]
    public void Adjustments_passed_in_come_on_top_of_the_contribution()
    {
        var simulation = Calculators.Calculator(0.1m, contribution: 100m).StartSimulation(1_000m);

        simulation.Adjust(50m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = 25m, AdjustmentAtEnd = -10m });

        result.Contribution.Nominal.ShouldBe(100m);
        result.Adjustment.Nominal.ShouldBe(165m);
        result.Interest.Nominal.ShouldBe(117.5m);
        result.ClosingBalance.Nominal.ShouldBe(1_282.5m);
    }

    [Fact]
    public void A_monthly_contribution_rises_at_the_start_of_every_year()
    {
        var results = Calculators.Calculator(0m, Period.Month, contribution: 100m, annualContributionIncrease: 0.1m)
            .CalculatePeriods(0m, 25);

        results.Take(12).Select(r => r.Contribution.Nominal).ShouldAllBe(contribution => contribution == 100m);
        results.Skip(12).Take(12).Select(r => r.Contribution.Nominal).ShouldAllBe(contribution => contribution == 110m);
        results[24].Contribution.Nominal.ShouldBe(121m);
        results[^1].ClosingBalance.Nominal.ShouldBe(12 * 100m + 12 * 110m + 121m);
    }

    [Fact]
    public void A_yearly_contribution_rises_every_period() =>
        Calculators.Calculator(0m, contribution: 100m, annualContributionIncrease: 0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 110m, 121m]);

    [Fact]
    public void A_negative_increase_lowers_the_contribution_every_year() =>
        Calculators.Calculator(0m, contribution: 100m, annualContributionIncrease: -0.5m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 50m, 25m]);

    [Fact]
    public void A_rising_withdrawal_takes_more_every_year() =>
        Calculators.Calculator(0m, contribution: -100m, annualContributionIncrease: 0.1m)
            .CalculatePeriods(10_000m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([-100m, -110m, -121m]);

    [Theory]
    [MemberData(nameof(GrowingAnnuities))]
    public void Rising_contributions_grow_like_a_growing_annuity(
        decimal rate,
        decimal increase,
        int periods,
        ContributionTiming timing)
    {
        var result = Calculators.Calculator(
                rate,
                contribution: 100m,
                timing: timing,
                annualContributionIncrease: increase)
            .CalculateFinal(1_000m, periods);

        var growth = Oracle.Compound(1_000m, rate, periods);
        var contributions = CompoundInterestOracle.GrowingContributions(100m, increase, rate, periods, timing);
        result.ClosingBalance.Nominal.ShouldBeApproximately(
            growth + contributions,
            Math.Abs(growth) + Math.Abs(contributions));
    }

    [Theory]
    [MemberData(nameof(MonthlyGrowth))]
    public void Rising_monthly_contributions_add_up_to_every_contribution_compounded_on_its_own(
        int months,
        ContributionTiming timing)
    {
        // 6 % a year, nominal, is exactly 0.5 % a month; the contribution rises by 3 % every twelve months.
        var result = Calculators.Calculator(
                0.06m,
                Period.Month,
                contribution: 100m,
                timing: timing,
                annualContributionIncrease: 0.03m,
                convention: AnnualRateConvention.Nominal)
            .CalculateFinal(1_000m, months);

        var growth = Oracle.Compound(1_000m, 0.005m, months);
        var contributions = CompoundInterestOracle.EachContribution(
            period => 100m * DecimalMath.Pow(1.03m, (period - 1) / 12),
            0.005m,
            months,
            timing);
        result.ClosingBalance.Nominal.ShouldBeApproximately(growth + contributions);
    }

    [Fact]
    public void Contributions_that_rise_with_inflation_keep_their_real_value()
    {
        var results = Calculators.Calculator(
                0.05m,
                contribution: 100m,
                annualContributionIncrease: 0.02m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(1_000m, 10);

        foreach (var result in results)
        {
            result.Contribution.Real.ShouldBeApproximately(100m);
        }
    }

    private static void AssertGrew(
        CompoundInterestPeriodResult result,
        decimal amount,
        decimal totalContributions,
        decimal growth,
        decimal contributions)
    {
        var scale = Math.Abs(growth) + Math.Abs(contributions);
        result.ClosingBalance.Nominal.ShouldBeApproximately(growth + contributions, scale);
        result.TotalAdjustments.Nominal.ShouldBe(totalContributions);
        result.TotalInterest.Nominal.ShouldBeApproximately(growth + contributions - amount - totalContributions, scale);
    }
}
