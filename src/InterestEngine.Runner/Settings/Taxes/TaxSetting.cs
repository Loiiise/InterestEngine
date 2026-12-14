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
    public IReadOnlyList<SettingsIssue> Check() => throw new NotImplementedException();
}
