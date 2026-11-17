namespace InterestEngine.Core;

/// <summary>The rates of one calculation, period by period, as picked by an <see cref="IRateSelector"/>.</summary>
/// <remarks>A path is not thread-safe.</remarks>
public interface IRatePath
{
    /// <summary>Picks the interest rate and the inflation of the next period. An engine calls it once per period.</summary>
    /// <param name="interestRate">The interest rate of the period, fixed or a range.</param>
    /// <param name="inflationRate">The inflation of the period, fixed or a range.</param>
    /// <exception cref="ArgumentException">
    /// The path does not accept one of the rates. A path that rejects a rate is left as it was.
    /// </exception>
    PeriodRates Next(Rate interestRate, Rate inflationRate);
}
