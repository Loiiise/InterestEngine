namespace InterestEngine.Pension.Tests;

// Taxes are not calculated yet, so the alternative takes the same money as the pension, at the same rates, and grows
// and pays out the same. The tax issue will set the two routes apart.
public class AlternativeTests
{
    public static TheoryData<int, int> Terms => Grid.Of([0, 1, 20], [1, 15]);

    [Theory]
    [MemberData(nameof(Terms))]
    public void Without_taxes_the_alternative_equals_the_pension(int accumulationYears, int payoutYears)
    {
        var results = Pensions.Calculator(
                0.05m,
                accumulationYears,
                payoutYears,
                contribution: 2_400m,
                annualContributionIncrease: 0.02m,
                annualInflationRate: 0.02m)
            .CalculatePeriods(25_000m, accumulationYears + payoutYears + 2);

        foreach (var result in results)
        {
            result.Alternative.ShouldBe(Pensions.PensionPot(result));
        }
    }

    [Fact]
    public void The_alternative_starts_with_the_starting_amount() =>
        Pensions.Calculator(0.05m, accumulationYears: 10, payoutYears: 10).CalculateFinal(30_000m, 1)
            .Alternative.OpeningBalance.ShouldBe(new Amount(30_000m, 30_000m));

    [Fact]
    public void The_alternative_takes_the_contributions_and_pays_out_over_the_payout_years()
    {
        // The pot holds 231 at the pension date, which pays out 133.1 at the end of both payout years at 10 %.
        var results = Pensions.Calculator(0.1m, accumulationYears: 2, payoutYears: 2, contribution: 100m)
            .CalculatePeriods(0m, 4);

        results.Select(r => r.Alternative.Contribution.Nominal).ShouldBe([100m, 100m, 0m, 0m]);
        results[1].Alternative.ClosingBalance.Nominal.ShouldBe(231m);
        results[2].Alternative.Payout.Nominal.ShouldBeApproximately(133.1m);
        results[3].Alternative.Payout.Nominal.ShouldBeApproximately(133.1m);
        results[3].Alternative.ClosingBalance.Nominal.ShouldBe(0m);
    }
}
