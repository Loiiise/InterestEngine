using InterestEngine.Data;
using InterestEngine.Data.Rates;

namespace InterestEngine.Runner;

/// <summary>
/// What history suggests for one of a page's rates: the range of <see cref="RateSummary.SuggestedRange"/>, rounded to a
/// tenth of a percentage point, with where it comes from.
/// </summary>
public sealed record RateSuggestion
{
    /// <summary>The kind of rate the figures are of.</summary>
    public required RateKind Kind { get; init; }

    /// <summary>
    /// The country whose figures these are: the one chosen, or the euro area (<see cref="Country.EuropeanUnion"/>) when
    /// the chosen country has too few years of this rate (see <see cref="RateSuggestions"/>).
    /// </summary>
    public required Country Country { get; init; }

    /// <summary>The first year counted.</summary>
    public required int FromYear { get; init; }

    /// <summary>The last year counted.</summary>
    public required int ToYear { get; init; }

    /// <summary>The number of years counted.</summary>
    public required int Count { get; init; }

    /// <summary>The average rate of those years, in the page's convention.</summary>
    public required decimal Average { get; init; }

    /// <summary>The lowest rate of the suggested range, rounded to a tenth of a percentage point.</summary>
    public required decimal Minimum { get; init; }

    /// <summary>The highest rate of the suggested range, rounded to a tenth of a percentage point.</summary>
    public required decimal Maximum { get; init; }

    /// <summary>The range as a page's setting, a new one every time.</summary>
    public RateSetting ToSetting() => new() { Minimum = Minimum, Maximum = Maximum };
}
