namespace InterestEngine.Runner;

/// <summary>
/// A problem with one setting. It names the setting and the rule, not a message: the web app turns it into a message in
/// the visitor's language.
/// </summary>
/// <param name="Field">
/// The path of the setting, as the properties are named: <c>Years</c>, <c>Return</c> (a whole rate),
/// <c>ContributionGrowth.InflationLinkage</c>, <c>Scenarios.Runs</c>, <c>AdditionalParts[0].Principal</c>.
/// </param>
/// <param name="Kind">The rule the setting breaks.</param>
/// <param name="Limit">The limit of the rule, for the message; <see langword="null"/> when the rule has none.</param>
public sealed record SettingsIssue(string Field, IssueKind Kind, decimal? Limit = null);

/// <summary>The rules a setting can break.</summary>
public enum IssueKind
{
    /// <summary>The value must be at least <see cref="SettingsIssue.Limit"/>.</summary>
    MustBeAtLeast,

    /// <summary>The value must be at most <see cref="SettingsIssue.Limit"/>.</summary>
    MustBeAtMost,

    /// <summary>The value must be above <see cref="SettingsIssue.Limit"/>, for example a rate above −100 %.</summary>
    MustBeAbove,

    /// <summary>The highest rate of a range is below the lowest.</summary>
    MaximumBelowMinimum,

    /// <summary>The value must be whole years, for example a loan's term when it is paid once a year.</summary>
    MustBeWholeYears,

    /// <summary>A value is needed, for example the payment of a fixed-payment loan.</summary>
    Required,

    /// <summary>The additional loan parts of a mortgage borrow more than the whole amount borrowed.</summary>
    PartsExceedAmount,

    /// <summary>A range of years ends before it starts.</summary>
    YearsReversed,

    /// <summary>The value isn't one of the choices, for example an undefined period or repayment type.</summary>
    NotDefined,
}
