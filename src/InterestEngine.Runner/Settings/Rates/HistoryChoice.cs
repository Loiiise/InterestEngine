using InterestEngine.Data;
using InterestEngine.Data.Rates;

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
    public IReadOnlyList<SettingsIssue> Check(string field)
    {
        var issues = new List<SettingsIssue>();
        if (!Enum.IsDefined(Country))
        {
            issues.Add(new SettingsIssue($"{field}.{nameof(Country)}", IssueKind.NotDefined));
            return issues;
        }

        if (!RateHistory.Kinds(Country).Contains(RateKind.Inflation))
        {
            issues.Add(new SettingsIssue($"{field}.{nameof(Country)}", IssueKind.UnknownReference));
            return issues;
        }

        var inflation = RateHistory.Series(Country, RateKind.Inflation);
        if (FromYear is { } from)
        {
            Checks.Between(issues, $"{field}.{nameof(FromYear)}", from, inflation.FirstYear, inflation.LastYear);
        }

        if (ToYear is { } to)
        {
            Checks.Between(issues, $"{field}.{nameof(ToYear)}", to, inflation.FirstYear, inflation.LastYear);
            if (FromYear is { } first && to < first + 1)
            {
                issues.Add(new SettingsIssue($"{field}.{nameof(ToYear)}", IssueKind.MustBeAtLeast, first + 1));
            }
        }

        return issues;
    }
}
