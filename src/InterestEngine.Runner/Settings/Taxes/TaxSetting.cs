using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// Tax rules under a name: the figures they're based on (a country's, or blank), the rules themselves, and whether they
/// were changed since. A settings file holds a list of them (<see cref="SettingsFile.TaxSettings"/>), and every engine that
/// can pay taxes names the one it uses.
/// </summary>
/// <remarks>
/// The rules are kept as values, so a file runs the rules it was written with. Rules that weren't changed follow their
/// figures, so the newest figures move on with the site (<see cref="TaxFigures.Refresh"/>); changed ones stay as they are.
/// </remarks>
public sealed class TaxSetting : ISettings
{
    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <summary>The name, unique among the tax settings of a file; <i>Netherlands (newest)</i> unless set.</summary>
    public string Name { get; set; } = "Netherlands (newest)";

    /// <summary>The figures the rules are based on; the newest Dutch figures unless set.</summary>
    public TaxChoice BasedOn { get; set; } = TaxChoice.Newest(Country.Netherlands);

    /// <summary>
    /// Whether <see cref="Rules"/> was changed since it was taken from <see cref="BasedOn"/>: a page sets it on every change,
    /// and picking figures or undoing clears it.
    /// </summary>
    public bool Changed { get; set; }

    /// <summary>The tax rules, as plain values; the newest Dutch figures unless set.</summary>
    public TaxSystemData Rules { get; set; } = TaxDefaults.Rules();

    /// <summary>
    /// Checks the setting: the figures it's based on and every value of its rules (<see cref="TaxRulesChecks"/>). The name
    /// is checked by the file, which knows the others (<see cref="SettingsFile.Check"/>).
    /// </summary>
    /// <returns>The problems; none when every taxed engine can use the setting.</returns>
    public IReadOnlyList<SettingsIssue> Check()
    {
        var issues = new List<SettingsIssue>();
        CheckBasedOn(issues);
        if (Rules is null)
        {
            issues.Add(new SettingsIssue(nameof(Rules), IssueKind.Required));
        }
        else
        {
            issues.AddRange(TaxRulesChecks.Check(Rules, nameof(Rules)));
        }

        return issues;
    }

    /// <summary>
    /// The figures the rules are based on: a defined kind; for a country, one with figures, and a year from its first
    /// figures up to <see cref="SettingsLimits.LastYear"/>. What a kind doesn't use isn't checked.
    /// </summary>
    private void CheckBasedOn(List<SettingsIssue> issues)
    {
        const string country = $"{nameof(BasedOn)}.{nameof(TaxChoice.Country)}";
        if (BasedOn is not { } choice)
        {
            issues.Add(new SettingsIssue(nameof(BasedOn), IssueKind.Required));
            return;
        }

        switch (choice.Kind)
        {
            case TaxChoiceKind.Country when !Enum.IsDefined(choice.Country):
                issues.Add(new SettingsIssue(country, IssueKind.NotDefined));
                break;
            case TaxChoiceKind.Country:
                var years = TaxSystemPresets.Years(choice.Country);
                if (years.Count == 0)
                {
                    issues.Add(new SettingsIssue(country, IssueKind.UnknownReference));
                }
                else if (choice.Year is { } year)
                {
                    Checks.Between(issues, $"{nameof(BasedOn)}.{nameof(TaxChoice.Year)}", year, years[0], SettingsLimits.LastYear);
                }

                break;
            case TaxChoiceKind.Blank:
                break;
            default:
                issues.Add(new SettingsIssue($"{nameof(BasedOn)}.{nameof(TaxChoice.Kind)}", IssueKind.NotDefined));
                break;
        }
    }
}
