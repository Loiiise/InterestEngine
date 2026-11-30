using InterestEngine.Data;

namespace InterestEngine.Runner;

/// <summary>
/// The history the rates are suggested from: a country's figures over a span of years (see <see cref="RateSuggestions"/>).
/// It only feeds the suggestions a page shows next to its rates, so no calculation changes with it.
/// </summary>
public sealed class HistoryChoice
{
    /// <summary>The country whose history is used; the Netherlands unless set.</summary>
    public Country Country { get; set; } = Country.Netherlands;

    /// <summary>The first year to count; the first year of each series when <see langword="null"/>.</summary>
    public int? FromYear { get; set; }

    /// <summary>The last year to count; the last year of each series when <see langword="null"/>.</summary>
    public int? ToYear { get; set; }

    /// <summary>
    /// Checks the choice: a defined country with a history; years within the country's inflation series, from its first
    /// year to its last; and a span of at least two years.
    /// </summary>
    /// <param name="field">The path of the choice in its settings, such as <c>History</c>.</param>
    /// <returns>The problems; none when the suggestions can use the choice.</returns>
    public IReadOnlyList<SettingsIssue> Check(string field) => []; // stub: no checks until implemented
}
