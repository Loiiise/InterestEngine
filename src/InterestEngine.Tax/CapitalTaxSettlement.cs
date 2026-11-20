namespace InterestEngine.Tax;

/// <summary>The outcome of settling the capital taxes of a pot at the end of a tax year.</summary>
/// <param name="Tax">The tax due, summed over the rules that apply in the year, in money of that moment.</param>
/// <param name="Position">The position after the settlement.</param>
public sealed record CapitalTaxSettlement(decimal Tax, CapitalTaxPosition Position);
