namespace InterestEngine.Core;

/// <summary>
/// Calculates several periods of a step-by-step calculation at once. An engine implements the batch calculations of
/// <see cref="IInterestEngine{TResult}"/> by running them on a fresh simulation.
/// </summary>
public static class SimulationExtensions
{
    /// <summary>Calculates a number of periods and returns the results of every period calculated so far.</summary>
    /// <typeparam name="TResult">The result of one period.</typeparam>
    /// <param name="simulation">The simulation to continue.</param>
    /// <param name="periods">The number of periods to calculate.</param>
    /// <returns>
    /// The <see cref="IInterestSimulation{TResult}.Results"/> of the simulation: on a fresh simulation, the result of
    /// every period just calculated.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="simulation"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="periods"/> is less than 1. Nothing is calculated.
    /// </exception>
    public static IReadOnlyList<TResult> Run<TResult>(this IInterestSimulation<TResult> simulation, int periods)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentOutOfRangeException.ThrowIfLessThan(periods, 1);

        for (var period = 0; period < periods; period++)
        {
            simulation.Next();
        }

        return simulation.Results;
    }

    /// <summary>Calculates one period per input and returns the results of every period calculated so far.</summary>
    /// <typeparam name="TResult">The result of one period.</typeparam>
    /// <param name="simulation">The simulation to continue.</param>
    /// <param name="periods">The changes for each period, one input per period.</param>
    /// <returns>
    /// The <see cref="IInterestSimulation{TResult}.Results"/> of the simulation: on a fresh simulation, the result of
    /// every period just calculated.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="simulation"/> or <paramref name="periods"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="periods"/> is empty. Nothing is calculated.</exception>
    public static IReadOnlyList<TResult> Run<TResult>(
        this IInterestSimulation<TResult> simulation,
        IReadOnlyList<PeriodInput> periods)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(periods);
        if (periods.Count == 0)
        {
            throw new ArgumentException("At least one period is required.", nameof(periods));
        }

        foreach (var input in periods)
        {
            simulation.Next(input);
        }

        return simulation.Results;
    }
}
