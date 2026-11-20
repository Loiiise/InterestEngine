namespace InterestEngine.Core;

/// <summary>
/// How a scenario picks a concrete value from every <see cref="Rate"/> range, each period.
/// </summary>
public enum Scenario
{
    /// <summary>
    /// The lowest interest rate combined with the highest inflation: the lowest nominal and real outcome for a positive
    /// balance. Contributions linked to inflation rise the most in this scenario, though, so with them its nominal
    /// outcome can come out above the others; its real outcome is still the lowest.
    /// </summary>
    Minimum,

    /// <summary>
    /// The highest interest rate combined with the lowest inflation: the highest nominal and real outcome for a positive
    /// balance. Contributions linked to inflation rise the least in this scenario, though, so with them its nominal
    /// outcome can come out below the others; its real outcome is still the highest.
    /// </summary>
    Maximum,

    /// <summary>The midpoint of every range.</summary>
    Average,

    /// <summary>
    /// Random values within every range. How they move from period to period, together and slowly or quickly, is set
    /// by a <see cref="RateMovement"/>; whatever the movement, each period's value is uniformly distributed over its
    /// range. A <see cref="ScenarioInterestEngine{TResult}"/> calculates it once per random run, as set by
    /// <see cref="RandomScenarioOptions.Runs"/>.
    /// </summary>
    Random,
}
