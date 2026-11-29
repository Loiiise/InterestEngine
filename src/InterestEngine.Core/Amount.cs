namespace InterestEngine.Core;

/// <summary>
/// A monetary amount in nominal terms (money of the moment it occurs) and in real terms (purchasing power at the
/// start of the calculation).
/// </summary>
/// <param name="Nominal">The amount in money of the moment it occurs.</param>
/// <param name="Real">The nominal amount divided by the price index at the moment it occurs.</param>
public readonly record struct Amount(decimal Nominal, decimal Real)
{
    /// <summary>An amount of money of a moment, with its real value at the price index of that moment.</summary>
    /// <param name="nominal">The amount in money of the moment.</param>
    /// <param name="priceIndex">The price index at the moment, 1 at the start of the calculation.</param>
    /// <returns>The amount, nominal and real: <paramref name="nominal"/> / <paramref name="priceIndex"/>.</returns>
    public static Amount Deflate(decimal nominal, decimal priceIndex) => new(nominal, nominal / priceIndex);

    /// <summary>Adds two amounts: the nominal values together, and the real values together.</summary>
    /// <remarks>
    /// Each real value keeps the price index of the moment its money moved, so the sum of the real values is the
    /// purchasing power of the two amounts together, the way every running total adds up.
    /// </remarks>
    /// <param name="left">The first amount.</param>
    /// <param name="right">The amount to add.</param>
    /// <returns>The sum, nominal and real.</returns>
    public static Amount operator +(Amount left, Amount right) =>
        new(left.Nominal + right.Nominal, left.Real + right.Real);

    /// <summary>Subtracts one amount from another: the nominal values, and the real values.</summary>
    /// <param name="left">The amount to subtract from.</param>
    /// <param name="right">The amount to subtract.</param>
    /// <returns>The difference, nominal and real.</returns>
    public static Amount operator -(Amount left, Amount right) =>
        new(left.Nominal - right.Nominal, left.Real - right.Real);
}
