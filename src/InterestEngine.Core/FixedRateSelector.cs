namespace InterestEngine.Core;

/// <summary>The default rate selector: it accepts fixed rates only.</summary>
internal sealed class FixedRateSelector : IRateSelector, IRatePath
{
    public const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioInterestEngine to calculate "
        + "all four.";

    public static FixedRateSelector Instance { get; } = new();

    // Fixed rates carry nothing over between periods, so every calculation can share this path.
    public IRatePath StartPath(Period period) => this;

    public PeriodRates Next(Rate interestRate, Rate inflationRate) =>
        new(Fixed(interestRate, nameof(interestRate)), Fixed(inflationRate, nameof(inflationRate)));

    private static decimal Fixed(Rate rate, string parameterName) =>
        rate.IsRange ? throw new ArgumentException(RangeMessage, parameterName) : rate.Minimum;
}
