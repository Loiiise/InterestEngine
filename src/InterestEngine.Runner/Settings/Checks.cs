namespace InterestEngine.Runner;

/// <summary>The rules the settings check, each adding an issue when a value breaks it.</summary>
internal static class Checks
{
    /// <summary>The value must be at least the limit.</summary>
    public static void AtLeast(List<SettingsIssue> issues, string field, decimal value, decimal limit)
    {
        if (value < limit)
        {
            issues.Add(new SettingsIssue(field, IssueKind.MustBeAtLeast, limit));
        }
    }

    /// <summary>The value must be at most the limit.</summary>
    public static void AtMost(List<SettingsIssue> issues, string field, decimal value, decimal limit)
    {
        if (value > limit)
        {
            issues.Add(new SettingsIssue(field, IssueKind.MustBeAtMost, limit));
        }
    }

    /// <summary>The value must be from the lowest to the highest; only the first limit it breaks is reported.</summary>
    public static void Between(List<SettingsIssue> issues, string field, decimal value, decimal lowest, decimal highest)
    {
        if (value < lowest)
        {
            issues.Add(new SettingsIssue(field, IssueKind.MustBeAtLeast, lowest));
        }
        else if (value > highest)
        {
            issues.Add(new SettingsIssue(field, IssueKind.MustBeAtMost, highest));
        }
    }

    /// <summary>The value must be above the limit.</summary>
    public static void Above(List<SettingsIssue> issues, string field, decimal value, decimal limit)
    {
        if (value <= limit)
        {
            issues.Add(new SettingsIssue(field, IssueKind.MustBeAbove, limit));
        }
    }

    /// <summary>
    /// The value must be at least the lowest, and at most the limit when <paramref name="limits"/>: a limit against typing
    /// errors (see <see cref="IEngineSettings.Check"/>), where the lowest is a rule of the engine.
    /// </summary>
    public static void Limited(List<SettingsIssue> issues, string field, decimal value, decimal lowest, decimal limit, bool limits)
    {
        if (limits)
        {
            Between(issues, field, value, lowest, limit);
        }
        else
        {
            AtLeast(issues, field, value, lowest);
        }
    }

    /// <summary>An agreed rate: above −100 %, and at most <see cref="RateSetting.Highest"/> when <paramref name="limits"/>.</summary>
    public static void Rate(List<SettingsIssue> issues, string field, decimal rate, bool limits = true)
    {
        Above(issues, field, rate, -1m);
        if (limits)
        {
            AtMost(issues, field, rate, RateSetting.Highest);
        }
    }

    /// <summary>
    /// A calendar year, when set: from <see cref="SettingsLimits.FirstYear"/> to <see cref="SettingsLimits.LastYear"/> when
    /// <paramref name="limits"/>, and otherwise at least 1, the first year the taxes know.
    /// </summary>
    public static void Year(List<SettingsIssue> issues, string field, int? year, bool limits = true)
    {
        if (year is { } value)
        {
            Limited(issues, field, value, limits ? SettingsLimits.FirstYear : 1, SettingsLimits.LastYear, limits);
        }
    }

    /// <summary>The value must be one of the choices.</summary>
    public static void Defined<TEnum>(List<SettingsIssue> issues, string field, TEnum value)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            issues.Add(new SettingsIssue(field, IssueKind.NotDefined));
        }
    }

    /// <summary>The path of an item in a list of settings, such as <c>OtherIncomes[0]</c>.</summary>
    public static string Item(string list, int index) => $"{list}[{index}]";
}
