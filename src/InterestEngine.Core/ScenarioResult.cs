namespace InterestEngine.Core;

/// <summary>The outcome of one period in each of the four scenarios.</summary>
/// <typeparam name="TResult">The per-period result of the engine that runs each scenario.</typeparam>
/// <param name="Minimum">The result of <see cref="Scenario.Minimum"/>.</param>
/// <param name="Maximum">The result of <see cref="Scenario.Maximum"/>.</param>
/// <param name="Average">The result of <see cref="Scenario.Average"/>.</param>
/// <param name="RandomRuns">The results of <see cref="Scenario.Random"/>, one per random run.</param>
public sealed record ScenarioResult<TResult>(
    TResult Minimum,
    TResult Maximum,
    TResult Average,
    RandomRuns<TResult> RandomRuns)
    where TResult : PeriodResult
{
    /// <summary>
    /// The result of the first random run: one possible path, to illustrate. It is not a statistic; take percentiles
    /// from <see cref="RandomRuns"/>.
    /// </summary>
    public TResult Random => RandomRuns[0];

    /// <summary>Gets the result of a scenario; for <see cref="Scenario.Random"/> that is <see cref="Random"/>.</summary>
    /// <param name="scenario">The scenario.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scenario"/> is not a defined value.</exception>
    public TResult this[Scenario scenario] => scenario switch
    {
        Scenario.Minimum => Minimum,
        Scenario.Maximum => Maximum,
        Scenario.Average => Average,
        Scenario.Random => Random,
        _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "The scenario is not a defined value."),
    };
}
