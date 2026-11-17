namespace InterestEngine.Core;

/// <summary>
/// How a scenario picks a concrete value from every <see cref="Rate"/> range, each period.
/// </summary>
public enum Scenario
{
    /// <summary>
    /// The lowest interest rate combined with the highest inflation:
    /// the lowest nominal and real outcome for a positive balance.
    /// </summary>
    Minimum,

    /// <summary>
    /// The highest interest rate combined with the lowest inflation:
    /// the highest nominal and real outcome for a positive balance.
    /// </summary>
    Maximum,

    /// <summary>The midpoint of every range.</summary>
    Average,

    /// <summary>
    /// A uniformly distributed random value within every range, drawn anew each period. A
    /// <see cref="ScenarioInterestEngine{TResult}"/> calculates it once per random run, as set by
    /// <see cref="RandomScenarioOptions.Runs"/>.
    /// </summary>
    Random,
}
