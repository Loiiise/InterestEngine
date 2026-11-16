namespace InterestEngine.Core;

/// <summary>A source of random numbers for <see cref="Scenario.Random"/>.</summary>
public interface IRandomSource
{
    /// <summary>Returns a random number that is at least 0 and less than 1.</summary>
    decimal NextFraction();
}
