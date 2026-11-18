namespace InterestEngine.Core;

/// <summary>How an annual rate turns into a rate per <see cref="Period"/>.</summary>
/// <remarks>Both conventions give the same rate for <see cref="Period.Year"/>; they differ for shorter periods.</remarks>
public enum AnnualRateConvention
{
    /// <summary>
    /// The annual rate is what the periods of a year add up to with compounding: the effective annual rate (AER,
    /// "effectieve rente"), the way savings rates and investment returns are quoted. A month gets
    /// (1 + annual)^(1/12) - 1, so twelve months give exactly the annual rate.
    /// </summary>
    Effective,

    /// <summary>
    /// The annual rate is the rate per period times the number of periods in a year: the nominal rate (APR). A month
    /// gets annual / 12, so twelve months compound to more than the annual rate, unless it is 0.
    /// </summary>
    Nominal,
}
