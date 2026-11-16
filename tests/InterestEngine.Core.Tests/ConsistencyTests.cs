namespace InterestEngine.Core.Tests;

// Generated runs: every combination of amount, interest rate, number of periods and inflation (0 means none).
public class ConsistencyTests
{
    public static TheoryData<decimal, decimal, int, decimal> Runs => Grid.Of(
        [1_000m, -250.5m, 0.01m],
        [0m, 0.0125m, 0.07m, -0.02m],
        [1, 7, 40],
        [0m, 0.025m]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var engine = Engine(rate, inflation);

        engine.CalculateFinal(amount, periods).ShouldBe(engine.CalculatePeriods(amount, periods)[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var engine = Engine(rate, inflation);
        var simulation = engine.StartSimulation(amount);

        for (var period = 0; period < periods; period++)
        {
            simulation.Next();
        }

        simulation.PeriodsCompleted.ShouldBe(periods);
        simulation.Results.ShouldBe(engine.CalculatePeriods(amount, periods));
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Calculating_with_inputs_equals_a_simulation_with_the_same_inputs(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var engine = Engine(rate, inflation);
        var inputs = GeneratedInputs(periods);
        var simulation = engine.StartSimulation(amount);

        var stepByStep = inputs.Select(input => simulation.Next(input)).ToList();

        engine.CalculatePeriods(amount, inputs).ShouldBe(stepByStep);
        engine.CalculateFinal(amount, inputs).ShouldBe(stepByStep[^1]);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_period_follows_from_the_previous_one(decimal amount, decimal rate, int periods, decimal inflation)
    {
        var inputs = GeneratedInputs(periods);
        var results = Engine(rate, inflation).CalculatePeriods(amount, inputs);

        PeriodResult? previous = null;
        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            var previousIndex = previous?.PriceIndex ?? 1m;

            result.PeriodNumber.ShouldBe(index + 1);
            result.OpeningBalance.ShouldBe(previous?.ClosingBalance ?? new Amount(amount, amount));
            result.PriceIndex.ShouldBe(previousIndex * (1m + result.InflationRate));
            result.RealInterestRate.ShouldBe(Oracle.FisherRate(result.InterestRate, result.InflationRate));
            result.Adjustment.ShouldBe(new Amount(
                inputs[index].AdjustmentAtStart + inputs[index].AdjustmentAtEnd,
                inputs[index].AdjustmentAtStart / previousIndex + inputs[index].AdjustmentAtEnd / result.PriceIndex));
            result.ClosingBalance.Nominal.ShouldBeApproximately(
                result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal);
            result.TotalAdjustments.ShouldBe(Add(previous?.TotalAdjustments, result.Adjustment));
            result.TotalInterest.ShouldBe(Add(previous?.TotalInterest, result.Interest));
            previous = result;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Real_values_are_nominal_values_divided_by_the_price_index(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        foreach (var result in Engine(rate, inflation).CalculatePeriods(amount, GeneratedInputs(periods)))
        {
            result.Interest.Real.ShouldBe(result.Interest.Nominal / result.PriceIndex);
            result.ClosingBalance.Real.ShouldBe(result.ClosingBalance.Nominal / result.PriceIndex);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Interest_is_the_balance_after_start_adjustments_times_the_rate(
        decimal amount,
        decimal rate,
        int periods,
        decimal inflation)
    {
        var inputs = GeneratedInputs(periods);
        var results = Engine(rate, inflation).CalculatePeriods(amount, inputs);

        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            var balanceBeforeInterest = result.OpeningBalance.Nominal + inputs[index].AdjustmentAtStart;

            result.InterestRate.ShouldBe(index % 3 == 2 ? 0.04m : rate);
            result.Interest.Nominal.ShouldBeApproximately(balanceBeforeInterest * result.InterestRate);
        }
    }

    private static StandardInterestEngine Engine(decimal rate, decimal inflation) =>
        Engines.Standard(rate, inflation == 0m ? null : inflation);

    /// <summary>
    /// Deterministic inputs that vary per period: deposits at the start, withdrawals at the end, a different
    /// inflation every second period and a different interest rate every third.
    /// </summary>
    private static PeriodInput[] GeneratedInputs(int periods) =>
    [
        .. Enumerable.Range(1, periods).Select(period => new PeriodInput
        {
            AdjustmentAtStart = period * 10m,
            AdjustmentAtEnd = -period,
            InflationRate = period % 2 == 0 ? Rate.Fixed(0.03m) : null,
            InterestRate = period % 3 == 0 ? Rate.Fixed(0.04m) : null,
        }),
    ];

    private static Amount Add(Amount? total, Amount amount) =>
        new((total?.Nominal ?? 0m) + amount.Nominal, (total?.Real ?? 0m) + amount.Real);
}
