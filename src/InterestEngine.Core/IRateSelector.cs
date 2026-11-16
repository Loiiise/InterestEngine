namespace InterestEngine.Core;

/// <summary>Picks the value of a <see cref="Rate"/> to apply in one period.</summary>
/// <remarks>An engine calls it once per period for the interest rate, and then once for the inflation.</remarks>
public interface IRateSelector
{
    /// <summary>Picks the interest rate to apply in one period.</summary>
    /// <param name="rate">The interest rate, fixed or a range.</param>
    /// <exception cref="ArgumentException">The selector does not accept <paramref name="rate"/>.</exception>
    decimal SelectInterestRate(Rate rate);

    /// <summary>Picks the inflation to apply in one period.</summary>
    /// <param name="rate">The inflation, fixed or a range.</param>
    /// <exception cref="ArgumentException">The selector does not accept <paramref name="rate"/>.</exception>
    decimal SelectInflationRate(Rate rate);
}
