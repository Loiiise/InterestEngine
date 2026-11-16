namespace InterestEngine.Core;

/// <summary>
/// Picks rates the way one scenario does: <see cref="Core.Scenario.Minimum"/> takes the lowest interest and the
/// highest inflation, <see cref="Core.Scenario.Maximum"/> the reverse, <see cref="Core.Scenario.Average"/> the
/// midpoints, and <see cref="Core.Scenario.Random"/> a uniformly distributed value within each range, drawn anew on
/// every call. A fixed rate is returned as it is.
/// </summary>
public sealed class ScenarioRateSelector : IRateSelector
{
    /// <summary>Creates the selector.</summary>
    /// <param name="scenario">The scenario to follow.</param>
    /// <param name="randomSource">
    /// The random numbers for <see cref="Core.Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
    /// <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scenario"/> is not a defined value.</exception>
    public ScenarioRateSelector(Scenario scenario, IRandomSource? randomSource = null)
    {
        throw new NotImplementedException();
    }

    /// <summary>The scenario this selector follows.</summary>
    public Scenario Scenario => throw new NotImplementedException();

    /// <inheritdoc />
    public decimal SelectInterestRate(Rate rate) => throw new NotImplementedException();

    /// <inheritdoc />
    public decimal SelectInflationRate(Rate rate) => throw new NotImplementedException();
}
