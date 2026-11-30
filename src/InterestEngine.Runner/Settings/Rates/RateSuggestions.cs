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
    public static RateSuggestion? Inflation(HistoryChoice history) => For(history, RateKind.Inflation);

    /// <summary>What history suggests for the return of savings: the rate of savings accounts.</summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <returns>The suggestion; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateSuggestion? Savings(HistoryChoice history) => For(history, RateKind.Savings);

    /// <summary>What history suggests for a loan's rate: the rate of new consumer credit.</summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <returns>The suggestion; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateSuggestion? ConsumerCredit(HistoryChoice history) => For(history, RateKind.ConsumerCredit);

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
    public static RateSuggestion? MortgageFollowUp(HistoryChoice history, int? fixedRatePeriodInMonths, AnnualRateConvention convention)
    {
        ArgumentNullException.ThrowIfNull(history);
        return MortgageKind(fixedRatePeriodInMonths) is { } kind ? For(history, kind, convention) : null;
    }

    /// <summary>
    /// The kind of mortgage rate for a fixed-rate period: up to 12 months variable, up to 60 the 1–5 years, up to 120 the
    /// 5–10 years, and above that over 10 years.
    /// </summary>
    /// <param name="fixedRatePeriodInMonths">The fixed-rate period in months.</param>
    /// <returns>The kind; <see langword="null"/> for no period, or one of no months.</returns>
    public static RateKind? MortgageKind(int? fixedRatePeriodInMonths) => fixedRatePeriodInMonths switch
    {
        null or <= 0 => null,
        <= 12 => RateKind.MortgageVariable,
        <= 60 => RateKind.MortgageFixed1To5Years,
        <= 120 => RateKind.MortgageFixed5To10Years,
        _ => RateKind.MortgageFixedOver10Years,
    };

    /// <summary>What history suggests for a kind of rate, in a convention (which inflation ignores: it is always effective).</summary>
    /// <param name="history">The country and years to suggest from.</param>
    /// <param name="kind">The kind of rate.</param>
    /// <param name="convention">How the page quotes the rate.</param>
    /// <returns>The suggestion; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined value.</exception>
    public static RateSuggestion? For(HistoryChoice history, RateKind kind, AnnualRateConvention convention = AnnualRateConvention.Effective)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of rate is not a defined value.");
        }

        if (history.Check(nameof(GeneralSettings.History)).Count > 0)
        {
            return null;
        }

        // The country's own figures, or the euro area's when it has more years where the country has too few.
        var country = history.Country;
        var count = YearsIn(country, kind, history);
        if (count < FewestYears && YearsIn(Country.EuropeanUnion, kind, history) > count)
        {
            country = Country.EuropeanUnion;
            count = YearsIn(country, kind, history);
        }

        if (count < 2)
        {
            return null;
        }

        var summary = RateHistory.Series(country, kind).Summarize(history.FromYear, history.ToYear);
        Func<decimal, decimal> quoted = kind != RateKind.Inflation && convention == AnnualRateConvention.Nominal
            ? rate => 12 * AnnualRates.ToPeriodRate(rate, Period.Month, AnnualRateConvention.Effective)
            : rate => rate;
        return new RateSuggestion
        {
            Kind = kind,
            Country = country,
            FromYear = summary.FromYear,
            ToYear = summary.ToYear,
            Count = summary.Count,
            Average = quoted(summary.Average),
            Minimum = Math.Round(quoted(summary.SuggestedRange.Minimum), 3, MidpointRounding.AwayFromZero),
            Maximum = Math.Round(quoted(summary.SuggestedRange.Maximum), 3, MidpointRounding.AwayFromZero),
        };
    }

    /// <summary>
    /// How the country's interest rates moved with its inflation over the span, all its interest rates together
    /// (<see cref="MovementEstimate.Pooled"/>), rounded to 0.05: a custom movement for the random futures. A country
    /// without interest rates gets the euro area's.
    /// </summary>
    /// <param name="history">The country and years to estimate from.</param>
    /// <returns>The movement; <see langword="null"/> when the choice has problems or there are too few years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="history"/> is <see langword="null"/>.</exception>
    public static RateMovement? Movement(HistoryChoice history)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (history.Check(nameof(GeneralSettings.History)).Count > 0)
        {
            return null;
        }

        var country = RateHistory.Kinds(history.Country).Any(kind => kind != RateKind.Inflation)
            ? history.Country
            : Country.EuropeanUnion;
        var inflation = RateHistory.Series(country, RateKind.Inflation);
        (RateSeries, RateSeries)[] pairs =
        [
            .. RateHistory.Kinds(country).Where(kind => kind != RateKind.Inflation)
                .Select(kind => (inflation, RateHistory.Series(country, kind))),
        ];
        if (Steps(pairs, history) < 3)
        {
            return null;
        }

        var movement = MovementEstimate.Pooled(pairs, history.FromYear, history.ToYear);
        return new RateMovement { Correlation = ToStep(movement.Correlation), Persistence = ToStep(movement.Persistence) };
    }

    /// <summary>The years of a country's series of a kind within the chosen span; none without a series.</summary>
    private static int YearsIn(Country country, RateKind kind, HistoryChoice history) =>
        RateHistory.Kinds(country).Contains(kind)
            ? RateHistory.Series(country, kind).Years.Count(year => Within(year.Year, history))
            : 0;

    /// <summary>The pairs of consecutive years within the span in which both rates of a pair are known, all pairs together.</summary>
    private static int Steps(IEnumerable<(RateSeries Inflation, RateSeries Interest)> pairs, HistoryChoice history) =>
        pairs.Sum(pair => pair.Interest.Years.Count(year =>
            Within(year.Year, history) && Within(year.Year + 1, history)
            && pair.Inflation.In(year.Year) is not null && pair.Inflation.In(year.Year + 1) is not null
            && pair.Interest.In(year.Year + 1) is not null));

    /// <summary>Whether a year is within the chosen span.</summary>
    private static bool Within(int year, HistoryChoice history) =>
        year >= (history.FromYear ?? int.MinValue) && year <= (history.ToYear ?? int.MaxValue);

    /// <summary>A value rounded to a step of 0.05.</summary>
    private static decimal ToStep(decimal value) => Math.Round(value * 20, MidpointRounding.AwayFromZero) / 20;
}
