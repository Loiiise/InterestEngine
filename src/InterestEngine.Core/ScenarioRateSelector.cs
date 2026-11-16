namespace InterestEngine.Core;

/// <summary>
/// Picks rates the way one scenario does: <see cref="Core.Scenario.Minimum"/> takes the lowest interest and the
/// highest inflation, <see cref="Core.Scenario.Maximum"/> the reverse, <see cref="Core.Scenario.Average"/> the
/// midpoints, and <see cref="Core.Scenario.Random"/> a uniformly distributed value within each range, drawn anew on
/// every call. A fixed rate is returned as it is.
/// </summary>
public sealed class ScenarioRateSelector : IRateSelector
{
    private readonly IRandomSource _randomSource;

    /// <summary>Creates the selector.</summary>
    /// <param name="scenario">The scenario to follow.</param>
    /// <param name="randomSource">
    /// The random numbers for <see cref="Core.Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
    /// <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scenario"/> is not a defined value.</exception>
    public ScenarioRateSelector(Scenario scenario, IRandomSource? randomSource = null)
    {
        if (!Enum.IsDefined(scenario))
        {
            throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "The scenario is not a defined value.");
        }

        Scenario = scenario;
        _randomSource = randomSource ?? new SystemRandomSource();
    }

    /// <summary>The scenario this selector follows.</summary>
    public Scenario Scenario { get; }

    /// <inheritdoc />
    public decimal SelectInterestRate(Rate rate) => Select(rate, forMinimum: rate.Minimum, forMaximum: rate.Maximum);

    /// <inheritdoc />
    public decimal SelectInflationRate(Rate rate) => Select(rate, forMinimum: rate.Maximum, forMaximum: rate.Minimum);

    private decimal Select(Rate rate, decimal forMinimum, decimal forMaximum)
    {
        // A fixed rate never consumes a random number.
        if (!rate.IsRange)
        {
            return rate.Minimum;
        }

        return Scenario switch
        {
            Scenario.Minimum => forMinimum,
            Scenario.Maximum => forMaximum,
            Scenario.Average => (rate.Minimum + rate.Maximum) / 2m,
            // Random: the constructor rejects undefined scenarios.
            _ => rate.Minimum + (rate.Maximum - rate.Minimum) * _randomSource.NextFraction(),
        };
    }
}
