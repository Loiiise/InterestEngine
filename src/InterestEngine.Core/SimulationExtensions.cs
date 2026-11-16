namespace InterestEngine.Core;

/// <summary>The batch calculations of <see cref="IInterestEngine{TResult}"/>, run on a fresh simulation.</summary>
internal static class SimulationExtensions
{
    /// <summary>Calculates a number of periods and returns the result of every period.</summary>
    public static IReadOnlyList<TResult> Run<TResult>(this IInterestSimulation<TResult> simulation, int periods)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(periods, 1);

        for (var period = 0; period < periods; period++)
        {
            simulation.Next();
        }

        return simulation.Results;
    }

    /// <summary>Calculates one period per input and returns the result of every period.</summary>
    public static IReadOnlyList<TResult> Run<TResult>(
        this IInterestSimulation<TResult> simulation,
        IReadOnlyList<PeriodInput> periods)
    {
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
