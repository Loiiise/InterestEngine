namespace InterestEngine.Pension.Tests;

// A 10 % return on round numbers keeps the hand-checked values exact. Every accumulation year starts with its
// contribution, so a contribution earns the return of its own year.
public class AccumulationTests
{
    public static TheoryData<decimal, decimal, decimal, int> Annuities => Grid.Of(
        [0m, 10_000m],
        [1_200m, 2_400.5m],
        [0m, 0.03m, 0.06m],
        [1, 10, 40]);

    public static TheoryData<decimal, decimal, int> GrowingAnnuities => Grid.Of(
        [0m, 0.03m, 0.07m],
        [0.02m, 0.07m, -0.05m],
        [1, 10, 40]);

    [Fact]
    public void A_contribution_earns_the_return_of_its_own_year()
    {
        var results = Pensions.Calculator(0.1m, accumulationYears: 3, payoutYears: 1, contribution: 100m)
            .CalculatePeriods(1_000m, 3);

        results.Select(r => r.Contribution.Nominal).ShouldBe([100m, 100m, 100m]);
        results.Select(r => r.Adjustment.Nominal).ShouldBe([100m, 100m, 100m]);
        results.Select(r => r.Interest.Nominal).ShouldBe([110m, 131m, 154.1m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_210m, 1_441m, 1_695.1m]);
        results.Select(r => r.TotalContributions.Nominal).ShouldBe([100m, 200m, 300m]);
    }

    [Fact]
    public void Nothing_is_paid_out_before_the_pension_date()
    {
        var results = Pensions.Calculator(0.06m, accumulationYears: 10, payoutYears: 5, contribution: 1_000m)
            .CalculatePeriods(5_000m, 10);

        foreach (var result in results)
        {
            result.Payout.ShouldBe(new Amount(0m, 0m));
            result.TotalPayouts.ShouldBe(new Amount(0m, 0m));
        }
    }

    [Theory]
    [MemberData(nameof(Annuities))]
    public void The_pot_at_the_pension_date_grows_like_an_annuity_due(
        decimal startingAmount,
        decimal contribution,
        decimal rate,
        int years)
    {
        var result = Pensions.Calculator(rate, accumulationYears: years, payoutYears: 1, contribution: contribution)
            .CalculateFinal(startingAmount, years);

        var growth = Oracle.Compound(startingAmount, rate, years);
        var contributions = Oracle.DepositsAtStart(contribution, rate, years);
        var scale = growth + contributions;
        result.ClosingBalance.Nominal.ShouldBeApproximately(growth + contributions, scale);
        result.TotalContributions.Nominal.ShouldBe(contribution * years);
        result.TotalAdjustments.Nominal.ShouldBe(contribution * years);
        result.TotalInterest.Nominal.ShouldBeApproximately(
            growth + contributions - startingAmount - contribution * years,
            scale);
    }

    [Theory]
    [MemberData(nameof(GrowingAnnuities))]
    public void Rising_contributions_grow_like_a_growing_annuity_due(decimal rate, decimal increase, int years)
    {
        var result = Pensions.Calculator(
                rate,
                accumulationYears: years,
                payoutYears: 1,
                contribution: 100m,
                annualContributionIncrease: increase)
            .CalculateFinal(1_000m, years);

        result.ClosingBalance.Nominal.ShouldBeApproximately(
            PensionOracle.PotAtPensionDate(1_000m, 100m, increase, rate, years));
    }

    [Fact]
    public void A_contribution_rises_every_year() =>
        Pensions.Calculator(0m, accumulationYears: 3, payoutYears: 1, contribution: 100m, annualContributionIncrease: 0.1m)
            .CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 110m, 121m]);

    [Fact]
    public void A_negative_increase_lowers_the_contribution_every_year() =>
        Pensions.Calculator(0m, accumulationYears: 3, payoutYears: 1, contribution: 100m, annualContributionIncrease: -0.5m)
            .CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 50m, 25m]);

    [Fact]
    public void Contributions_stop_at_the_pension_date()
    {
        var results = Pensions.Calculator(
                0.1m,
                accumulationYears: 2,
                payoutYears: 3,
                contribution: 100m,
                annualContributionIncrease: 0.1m)
            .CalculatePeriods(0m, 5);

        results.Select(r => r.Contribution.Nominal).ShouldBe([100m, 110m, 0m, 0m, 0m]);
        results.Select(r => r.TotalContributions.Nominal).ShouldBe([100m, 210m, 210m, 210m, 210m]);
    }

    [Fact]
    public void Without_a_contribution_the_pot_only_grows()
    {
        var options = new PensionOptions
        {
            AnnualInterestRate = Rate.Fixed(0.05m),
            AccumulationYears = 3,
            PayoutYears = 1,
        };

        var results = new PensionCalculator(options).CalculatePeriods(1_000m, 3);

        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_050m, 1_102.5m, 1_157.625m]);
        foreach (var result in results)
        {
            result.Contribution.ShouldBe(new Amount(0m, 0m));
            result.Adjustment.ShouldBe(new Amount(0m, 0m));
        }
    }

    [Fact]
    public void Without_accumulation_years_no_contribution_is_made()
    {
        var results = Pensions.Calculator(0.1m, accumulationYears: 0, payoutYears: 2, contribution: 100m)
            .CalculatePeriods(1_000m, 2);

        results.Select(r => r.Contribution.Nominal).ShouldAllBe(contribution => contribution == 0m);
        results[^1].TotalContributions.Nominal.ShouldBe(0m);
    }
}
