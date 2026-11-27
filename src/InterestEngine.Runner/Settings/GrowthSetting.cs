using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// How an amount changes from year to year: a contribution, an income or the value of a home. A page offers three
/// choices: it stays the same, it rises with prices, or a custom increase plus a share of inflation.
/// </summary>
public sealed class GrowthSetting
{
    /// <summary>Which of the three choices; <see cref="GrowthKind.FollowsInflation"/> unless set.</summary>
    public GrowthKind Kind { get; set; } = GrowthKind.FollowsInflation;

    /// <summary>The yearly increase of a <see cref="GrowthKind.Custom"/> growth, as a fraction; above −100 %.</summary>
    public decimal AnnualIncrease { get; set; }

    /// <summary>The share of last year's inflation a <see cref="GrowthKind.Custom"/> growth follows, from 0 to 1.</summary>
    public decimal InflationLinkage { get; set; }

    /// <summary>
    /// The engine's <see cref="Indexation"/>: <see cref="Indexation.None"/>, <see cref="Indexation.Inflation"/>, or the
    /// custom increase and linkage. The custom values are ignored for the other two choices.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A custom value is out of range; <see cref="Check"/> reports it first.</exception>
    public Indexation ToIndexation() => Kind switch
    {
        GrowthKind.Stays => Indexation.None,
        GrowthKind.FollowsInflation => Indexation.Inflation,
        GrowthKind.Custom => new Indexation { AnnualIncrease = AnnualIncrease, InflationLinkage = InflationLinkage },
        _ => throw new ArgumentOutOfRangeException(nameof(Kind), Kind, "The growth is not a defined value."),
    };

    /// <summary>
    /// Checks the growth: a custom increase must be above −100 % and a custom linkage from 0 to 1. The values of the
    /// other choices aren't used, so they aren't checked.
    /// </summary>
    /// <param name="field">The path of the growth in its settings, such as <c>ContributionGrowth</c>.</param>
    public IReadOnlyList<SettingsIssue> Check(string field)
    {
        var issues = new List<SettingsIssue>();
        Checks.Defined(issues, $"{field}.{nameof(Kind)}", Kind);
        if (Kind == GrowthKind.Custom)
        {
            Checks.Above(issues, $"{field}.{nameof(AnnualIncrease)}", AnnualIncrease, -1m);
            Checks.Between(issues, $"{field}.{nameof(InflationLinkage)}", InflationLinkage, 0m, 1m);
        }

        return issues;
    }
}

/// <summary>The three ways an amount can change from year to year.</summary>
public enum GrowthKind
{
    /// <summary>It stays the same.</summary>
    Stays,

    /// <summary>It rises with prices: it follows all of last year's inflation.</summary>
    FollowsInflation,

    /// <summary>A yearly increase plus a share of last year's inflation.</summary>
    Custom,
}
