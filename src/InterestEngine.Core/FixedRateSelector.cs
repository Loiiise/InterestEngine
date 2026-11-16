namespace InterestEngine.Core;

/// <summary>The default rate selector: it accepts fixed rates only.</summary>
internal sealed class FixedRateSelector : IRateSelector
{
    public const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioInterestEngine to calculate "
        + "all four.";

    public static FixedRateSelector Instance { get; } = new();

    public decimal SelectInterestRate(Rate rate) => Select(rate);

    public decimal SelectInflationRate(Rate rate) => Select(rate);

    private static decimal Select(Rate rate) =>
        rate.IsRange ? throw new ArgumentException(RangeMessage, nameof(rate)) : rate.Minimum;
}
