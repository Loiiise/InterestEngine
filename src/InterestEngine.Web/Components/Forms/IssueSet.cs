using InterestEngine.Runner;

namespace InterestEngine.Web.Components.Forms;

/// <summary>
/// The issues of a page's settings, cascaded to its fields, so each field finds its own by the path of its setting: the
/// issue of the setting itself, or else the first one of a part of it (<c>Inflation</c> also covers the rate's parts).
/// </summary>
public sealed class IssueSet(IReadOnlyList<SettingsIssue> issues)
{
    /// <summary>No issues.</summary>
    public static IssueSet None { get; } = new([]);

    /// <summary>Every issue, in the order of the settings.</summary>
    public IReadOnlyList<SettingsIssue> All => issues;

    /// <summary>Whether there are any.</summary>
    public bool Any => issues.Count > 0;

    /// <summary>The issue of a setting, or of a part of it; <see langword="null"/> when there is none.</summary>
    public SettingsIssue? For(string? path) =>
        path is null
            ? null
            : issues.FirstOrDefault(issue => issue.Field == path)
              ?? issues.FirstOrDefault(issue =>
                  issue.Field.StartsWith(path + ".", StringComparison.Ordinal)
                  || issue.Field.StartsWith(path + "[", StringComparison.Ordinal));

    /// <summary>Whether a setting or a part of it has an issue.</summary>
    public bool Has(string path) => For(path) is not null;
}
