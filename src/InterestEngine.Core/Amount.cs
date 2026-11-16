namespace InterestEngine.Core;

/// <summary>
/// A monetary amount in nominal terms (money of the moment it occurs) and in real terms (purchasing power at the
/// start of the calculation).
/// </summary>
/// <param name="Nominal">The amount in money of the moment it occurs.</param>
/// <param name="Real">The nominal amount divided by the price index at the moment it occurs.</param>
public readonly record struct Amount(decimal Nominal, decimal Real);
