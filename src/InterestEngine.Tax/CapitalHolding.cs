using InterestEngine.Core;

namespace InterestEngine.Tax;

/// <summary>One holding of a taxpayer in <see cref="CapitalTaxItems"/>: what it holds, and its figures of the year.</summary>
/// <param name="AssetClass">What it holds, which decides the capital taxes of the system that apply to it.</param>
/// <param name="Year">
/// Its figures of the year, in money of that year: <see cref="CapitalTaxYear.OpeningBalance"/> and
/// <see cref="CapitalTaxYear.Return"/>. <see cref="CapitalTaxYear.RealizedGain"/> isn't used, as the taxes on realized
/// gains stay with each holding.
/// </param>
public readonly record struct CapitalHolding(AssetClass AssetClass, CapitalTaxYear Year)
{
    /// <summary>The currency of the figures in <see cref="Year"/>. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
