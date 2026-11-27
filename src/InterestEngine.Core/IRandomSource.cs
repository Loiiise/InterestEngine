namespace InterestEngine.Core;

/// <summary>A source of random numbers for <see cref="Scenario.Random"/>.</summary>
public interface IRandomSource
{
    /// <summary>Returns a random number that is at least 0 and less than 1.</summary>
    decimal NextFraction();

    /// <summary>
    /// Splits off a source for one calculation of <see cref="Scenario.Random"/>. A <see cref="ScenarioRateSelector"/>
    /// gives every rate path it starts a source split off its own, so each random run of a
    /// <see cref="ScenarioInterestEngine{TResult}"/> draws numbers of its own: a run doesn't depend on the other runs, or
    /// on how many there are.
    /// </summary>
    /// <remarks>Splits come in a fixed order: the n-th source split off a seeded source draws the same numbers every time.</remarks>
    IRandomSource Split();
}
