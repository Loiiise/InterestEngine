namespace InterestEngine.CompoundInterest.Tests;

// Generated runs: every combination of starting amount, contribution, timing and period, with a contribution that
// rises every year and inflation.
public class ConsistencyTests
{
    private const int Periods = 40;
    private const decimal Increase = 0.03m;

    public static TheoryData<decimal, decimal, ContributionTiming, Period> Runs => Grid.Of(
        [0m, 1_000m, 25_000.5m],
        [0m, 150m, -400m],
        Enum.GetValues<ContributionTiming>(),
        Enum.GetValues<Period>());

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(
        decimal amount,
        decimal contribution,
        ContributionTiming timing,
        Period period)
    {
        var calculator = Calculator(contribution, timing, period);

        calculator.CalculateFinal(amount, Periods).ShouldBe(calculator.CalculatePeriods(amount, Periods)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(
        decimal amount,
        decimal contribution,
        ContributionTiming timing,
        Period period)
    {
        var calculator = Calculator(contribution, timing, period);
        var simulation = calculator.StartSimulation(amount);

        for (var step = 0; step < Periods; step++)
        {
            simulation.Next();
        }

        simulation.PeriodsCompleted.ShouldBe(Periods);
        simulation.Results.ShouldBe(calculator.CalculatePeriods(amount, Periods));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_period_follows_from_the_previous_one(
        decimal amount,
        decimal contribution,
        ContributionTiming timing,
        Period period)
    {
        var periodsPerYear = period == Period.Month ? 12 : 1;
        var results = Calculator(contribution, timing, period).CalculatePeriods(amount, Periods);

        CompoundInterestPeriodResult? previous = null;
        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            var planned = contribution * DecimalMath.Pow(1m + Increase, index / periodsPerYear);
            var priceIndexWhenDue = timing == ContributionTiming.Start ? previous?.PriceIndex ?? 1m : result.PriceIndex;

            result.PeriodNumber.ShouldBe(index + 1);
            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(amount, amount));
            result.Adjustment.ShouldBe(result.Contribution);
            result.Shortfall.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            (result.Contribution.Nominal - result.Shortfall.Nominal).ShouldBe(planned, 1e-20m);
            result.Contribution.Real.ShouldBe(result.Contribution.Nominal / priceIndexWhenDue);
            result.Shortfall.Real.ShouldBe(result.Shortfall.Nominal / priceIndexWhenDue);
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal);
            result.ClosingBalance.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            previous = result;
        }
    }

    [Fact]
    public void The_calculator_can_be_reused()
    {
        var calculator = Calculator(150m, ContributionTiming.Start, Period.Month);

        calculator.CalculatePeriods(1_000m, 24).ShouldBe(calculator.CalculatePeriods(1_000m, 24));
    }

    [Fact]
    public void Simulations_of_the_same_calculator_are_independent()
    {
        var calculator = Calculator(-400m, ContributionTiming.End, Period.Year);
        var first = calculator.StartSimulation(1_000m);
        var second = calculator.StartSimulation(1_000m);

        first.Next();
        first.Adjust(5_000m);
        first.Next();
        var result = second.Next();

        result.ShouldBe(calculator.CalculateFinal(1_000m, 1));
        second.PeriodsCompleted.ShouldBe(1);
    }

    private static CompoundInterestCalculator Calculator(decimal contribution, ContributionTiming timing, Period period) =>
        Calculators.Calculator(
            0.045m,
            period,
            contribution,
            timing,
            annualContributionIncrease: Increase,
            annualInflationRate: 0.02m);
}
