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

    /// <summary>An agreed rate: above −100 % and at most <see cref="RateSetting.Highest"/>.</summary>
    public static void Rate(List<SettingsIssue> issues, string field, decimal rate)
    {
        Above(issues, field, rate, -1m);
        AtMost(issues, field, rate, RateSetting.Highest);
    }

    /// <summary>A calendar year, when set: from <see cref="SettingsLimits.FirstYear"/> to <see cref="SettingsLimits.LastYear"/>.</summary>
    public static void Year(List<SettingsIssue> issues, string field, int? year)
    {
        if (year is { } value)
        {
            Between(issues, field, value, SettingsLimits.FirstYear, SettingsLimits.LastYear);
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
