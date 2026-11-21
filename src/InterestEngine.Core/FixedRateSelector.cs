namespace InterestEngine.Core;

/// <summary>
/// A rate selector that accepts fixed rates only: its path returns the fixed values it is given and rejects a range.
/// It is the default of every engine, and the selector an engine built from other engines can give the engines inside
/// it, which get every rate passed in.
/// </summary>
public sealed class FixedRateSelector : IRateSelector, IRatePath
{
    internal const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioInterestEngine to calculate "
        + "all four.";

    private FixedRateSelector()
    {
    }

    /// <summary>The selector. Fixed rates carry nothing over between periods, so every calculation can share it.</summary>
    public static FixedRateSelector Instance { get; } = new();

    /// <inheritdoc />
    /// <remarks>It returns itself, for every period.</remarks>
    public IRatePath StartPath(Period period) => this;

    /// <inheritdoc />
    /// <exception cref="ArgumentException"><paramref name="interestRate"/> or <paramref name="inflationRate"/> is a range.</exception>
    public PeriodRates Next(Rate interestRate, Rate inflationRate) =>
        new(Fixed(interestRate, nameof(interestRate)), Fixed(inflationRate, nameof(inflationRate)));

    private static decimal Fixed(Rate rate, string parameterName) =>
        rate.IsRange ? throw new ArgumentException(RangeMessage, parameterName) : rate.Minimum;
}
