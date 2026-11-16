namespace InterestEngine.Core;

/// <summary>Calculates interest on an amount over a number of periods.</summary>
/// <typeparam name="TResult">
/// The result of one period: a <see cref="PeriodResult"/> for engines that follow one scenario, or a
/// <see cref="ScenarioResult{TResult}"/> for engines that follow all four.
/// </typeparam>
public interface IInterestEngine<TResult>
{
    /// <summary>The length of one period.</summary>
    Period Period { get; }

    /// <summary>Calculates a number of periods and returns the result of the last one.</summary>
    /// <param name="startingAmount">The balance at the start of the first period.</param>
    /// <param name="periods">The number of periods to calculate.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="periods"/> is less than 1.</exception>
    TResult CalculateFinal(decimal startingAmount, int periods);

    /// <summary>Calculates one period per input and returns the result of the last one.</summary>
    /// <param name="startingAmount">The balance at the start of the first period.</param>
    /// <param name="periods">The changes for each period, one input per period.</param>
    /// <exception cref="ArgumentNullException"><paramref name="periods"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="periods"/> is empty.</exception>
    TResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods);

    /// <summary>Calculates a number of periods and returns the result of every period.</summary>
    /// <param name="startingAmount">The balance at the start of the first period.</param>
    /// <param name="periods">The number of periods to calculate.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="periods"/> is less than 1.</exception>
    IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, int periods);

    /// <summary>Calculates one period per input and returns the result of every period.</summary>
    /// <param name="startingAmount">The balance at the start of the first period.</param>
    /// <param name="periods">The changes for each period, one input per period.</param>
    /// <exception cref="ArgumentNullException"><paramref name="periods"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="periods"/> is empty.</exception>
    IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, IReadOnlyList<PeriodInput> periods);

    /// <summary>Starts a step-by-step calculation.</summary>
    /// <param name="startingAmount">The balance at the start of the first period.</param>
    IInterestSimulation<TResult> StartSimulation(decimal startingAmount);
}
