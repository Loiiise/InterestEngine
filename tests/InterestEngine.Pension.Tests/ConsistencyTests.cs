namespace InterestEngine.Pension.Tests;

// Generated runs: with and without accumulation years and a starting amount, with rising contributions and inflation,
// and for longer than the accumulation and payout years together.
public class ConsistencyTests
{
    private const int Years = 16;

    public static TheoryData<int, int, decimal> Runs => Grid.Of<int, int, decimal>([0, 5], [1, 8], [0m, 50_000m]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(
        int accumulationYears,
        int payoutYears,
        decimal startingAmount)
    {
        var calculator = Calculator(accumulationYears, payoutYears);

        calculator.CalculateFinal(startingAmount, Years)
            .ShouldBe(calculator.CalculatePeriods(startingAmount, Years)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(
        int accumulationYears,
        int payoutYears,
        decimal startingAmount)
    {
        var calculator = Calculator(accumulationYears, payoutYears);
        var simulation = calculator.StartSimulation(startingAmount);

        for (var year = 0; year < Years; year++)
        {
            simulation.Next();
        }

        simulation.PeriodsCompleted.ShouldBe(Years);
        simulation.Results.ShouldBe(calculator.CalculatePeriods(startingAmount, Years));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_year_of_both_routes_follows_from_the_previous_one(
        int accumulationYears,
        int payoutYears,
        decimal startingAmount)
    {
        var results = Calculator(accumulationYears, payoutYears).CalculatePeriods(startingAmount, Years);

        ShouldFollowYearByYear([.. results.Select(Pensions.PensionPot)], startingAmount);
        ShouldFollowYearByYear([.. results.Select(result => result.Alternative)], startingAmount);
    }

    [Fact]
    public void The_calculator_can_be_reused()
    {
        var calculator = Calculator(5, 8);

        calculator.CalculatePeriods(50_000m, Years).ShouldBe(calculator.CalculatePeriods(50_000m, Years));
    }

    [Fact]
    public void Simulations_of_the_same_calculator_are_independent()
    {
        var calculator = Calculator(5, 8);
        var first = calculator.StartSimulation(50_000m);
        var second = calculator.StartSimulation(50_000m);

        first.Next();
        first.Adjust(-5_000m);
        first.Next();
        var result = second.Next();

        result.ShouldBe(calculator.CalculateFinal(50_000m, 1));
        second.PeriodsCompleted.ShouldBe(1);
    }

    /// <summary>Checks that every year of one route follows from the year before it, and from the starting amount.</summary>
    private static void ShouldFollowYearByYear(IReadOnlyList<PotPeriodResult> results, decimal startingAmount)
    {
        // The largest amounts of the runs stay below this, so it is the scale every comparison is made at.
        const decimal scale = 250_000m;

        PotPeriodResult? previous = null;
        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            result.PeriodNumber.ShouldBe(index + 1);
            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(startingAmount, startingAmount));
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal,
                scale);
            result.Adjustment.Nominal.ShouldBeApproximately(result.Contribution.Nominal - result.Payout.Nominal, scale);
            result.Contribution.Real.ShouldBeApproximately(
                result.Contribution.Nominal / (previous?.PriceIndex ?? 1m),
                scale);
            result.Payout.Real.ShouldBeApproximately(result.Payout.Nominal / result.PriceIndex, scale);
            result.TotalContributions.Nominal.ShouldBeApproximately(
                (previous?.TotalContributions.Nominal ?? 0m) + result.Contribution.Nominal,
                scale);
            result.TotalPayouts.Nominal.ShouldBeApproximately(
                (previous?.TotalPayouts.Nominal ?? 0m) + result.Payout.Nominal,
                scale);
            result.TotalInterest.Nominal.ShouldBeApproximately(
                (previous?.TotalInterest.Nominal ?? 0m) + result.Interest.Nominal,
                scale);
            result.Contribution.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.Payout.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.ClosingBalance.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            (result.Contribution.Nominal == 0m || result.Payout.Nominal == 0m).ShouldBeTrue();
            previous = result;
        }
    }

    private static PensionCalculator Calculator(int accumulationYears, int payoutYears) =>
        Pensions.Calculator(
            0.05m,
            accumulationYears,
            payoutYears,
            contribution: 6_000m,
            annualContributionIncrease: 0.02m,
            annualInflationRate: 0.02m);
}
