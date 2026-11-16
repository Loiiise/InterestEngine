namespace InterestEngine.Core;

/// <summary>The default rate selector: it accepts fixed rates only.</summary>
internal sealed class FixedRateSelector : IRateSelector
{
    public static FixedRateSelector Instance { get; } = new();

    public decimal SelectInterestRate(Rate rate) => throw new NotImplementedException();

    public decimal SelectInflationRate(Rate rate) => throw new NotImplementedException();
}
