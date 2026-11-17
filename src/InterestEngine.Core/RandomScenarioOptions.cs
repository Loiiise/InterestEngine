namespace InterestEngine.Core;

/// <summary>How a <see cref="ScenarioInterestEngine{TResult}"/> calculates <see cref="Scenario.Random"/>.</summary>
public sealed record RandomScenarioOptions
{
    /// <summary>The number of random runs when none is given.</summary>
    public const int DefaultRuns = 1_000;

    /// <summary>
    /// The number of random paths to calculate, at least 1. Their results give the percentiles of every figure; a
    /// single run is one possible path, not a statistic.
    /// </summary>
    public int Runs { get; init; } = DefaultRuns;

    /// <summary>
    /// How the random interest rate and inflation move from period to period: together, and slowly or quickly.
    /// </summary>
    public RateMovement Movement { get; init; } = RateMovement.Default;
}
