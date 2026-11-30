using InterestEngine.Core;
using InterestEngine.Data;
using InterestEngine.Data.Rates;

namespace InterestEngine.Runner;

/// <summary>
/// What history suggests for a page's rates (see docs/rates.md): for every rate a page asks for that the history covers,
/// the range of <see cref="RateSeries.Summarize"/> over the chosen span, rounded to a tenth of a percentage point; and for a
/// custom movement of the random futures, the country's own estimate.
/// </summary>
/// <remarks>
/// <para>
/// A country with fewer than <see cref="FewestYears"/> years of a rate in the span, or none at all, gets the euro area's
/// figures (<see cref="Country.EuropeanUnion"/>) when the euro area has more years in the same span; otherwise the
/// country's own, when it has at least two.
/// </para>
/// <para>
/// The history holds annual rates with compounding (effective), as the ECB reports them. A rate quoted nominally, as a
/// Dutch mortgage is (annual / 12), gets the nominal rate that compounds to the same.
/// </para>
/// </remarks>
public static class RateSuggestions
{
    /// <summary>The fewest years of a country's own figures a suggestion takes before it takes the euro area's.</summary>
    public const int FewestYears = 10;

    /// <summary>What history suggests for inflation.</summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <returns>The suggestion; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateSuggestion? Inflation(HistoryChoice history) => throw new NotImplementedException();

    /// <summary>What history suggests for the return of savings: the rate of savings accounts.</summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <returns>The suggestion; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateSuggestion? Savings(HistoryChoice history) => throw new NotImplementedException();

    /// <summary>What history suggests for a loan's rate: the rate of new consumer credit.</summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <returns>The suggestion; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateSuggestion? ConsumerCredit(HistoryChoice history) => throw new NotImplementedException();

    /// <summary>
    /// What history suggests for a mortgage's follow-up rate (<i>vervolgrente</i>): the rate of new mortgages fixed for
    /// as long as the mortgage's fixed-rate period (<see cref="MortgageKind"/>), in the mortgage's convention.
    /// </summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <param name="fixedRatePeriodInMonths">The fixed-rate period; <see langword="null"/> when the rate is fixed for the whole term.</param>
    /// <param name="convention">How the mortgage quotes its rate.</param>
    /// <returns>
    /// The suggestion; <see langword="null"/> without a follow-up rate, when the choice has problems or there are too few
    /// years.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateSuggestion? MortgageFollowUp(HistoryChoice history, int? fixedRatePeriodInMonths, AnnualRateConvention convention) =>
        throw new NotImplementedException();

    /// <summary>
    /// The kind of mortgage rate for a fixed-rate period: up to 12 months variable, up to 60 the 1–5 years, up to 120 the
    /// 5–10 years, and above that over 10 years.
    /// </summary>
    /// <param name="fixedRatePeriodInMonths">The fixed-rate period in months.</param>
    /// <returns>The kind; <see langword="null"/> for no period, or one of no months.</returns>
    public static RateKind? MortgageKind(int? fixedRatePeriodInMonths) => throw new NotImplementedException();

    /// <summary>What history suggests for a kind of rate, in a convention (which inflation ignores: it is always effective).</summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <param name="kind">The kind of rate.</param>
    /// <param name="convention">How the page quotes the rate.</param>
    /// <returns>The suggestion; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined value.</exception>
    public static RateSuggestion? For(HistoryChoice history, RateKind kind, AnnualRateConvention convention = AnnualRateConvention.Effective) =>
        throw new NotImplementedException();

    /// <summary>
    /// How the country's interest rates moved with its inflation over the span, all its interest rates together
    /// (<see cref="MovementEstimate.Pooled"/>), rounded to 0.05: a custom movement for the random futures. A country
    /// without interest rates gets the euro area's.
    /// </summary>
    /// <param name="history">The country and years to estimate from.</param>
    /// <returns>The movement; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateMovement? Movement(HistoryChoice history) => throw new NotImplementedException();
}
