using InterestEngine.Core;
using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The settings every calculation shares, which the Settings page edits: the tax rules, how prices rise, the random
/// futures, the start year and the currency. <see cref="ApplyTo"/> copies them into a page's settings before it checks or
/// calculates them.
/// </summary>
/// <remarks>
/// <para>
/// Copying them in keeps every page's settings a whole description of its calculation: the runners, the estimate and the
/// reports work as they did, a report's snapshot tells when a change on the Settings page put its results out of date,
/// and a page's settings can be exported on their own.
/// </para>
/// <para>
/// The tax rules are kept as values, together with where they came from (<see cref="TaxChoice"/>) and whether they were
/// changed since (<see cref="TaxRulesChanged"/>). Rules that weren't changed follow their preset, so the newest figures
/// move on with the site (<see cref="TaxPresetCatalog.Refresh"/>); changed ones stay as they are.
/// </para>
/// </remarks>
public sealed class GeneralSettings : ISettings
{
    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <summary>The calendar year the calculations start in; it labels the years and starts the taxes. 2026 unless set.</summary>
    public int StartYear { get; set; } = 2026;

    /// <summary>The currency of every amount; euros unless set.</summary>
    public Currency Currency { get; set; } = Currency.EUR;

    /// <summary>
    /// Inflation per year, as a range: 1–3 % unless set. The loan, which only uses it for amounts in today's money, takes
    /// the expected rate.
    /// </summary>
    public RateSetting Inflation { get; set; } = new() { Minimum = 0.01m, Maximum = 0.03m };

    /// <summary>
    /// Whether, and how, a calculation with a range takes random futures. <see cref="ScenarioSettings.Runs"/> is the number
    /// for a calculator; the plan takes <see cref="PlanRuns"/>.
    /// </summary>
    public ScenarioSettings Scenarios { get; set; } = new();

    /// <summary>
    /// The random futures a plan takes, from 1 to <see cref="ScenarioSettings.MaximumRuns"/>: fewer than a calculator, as
    /// a plan month costs as much as several periods of an engine. <see cref="PlanSettings.DefaultRuns"/> unless set.
    /// </summary>
    public int PlanRuns { get; set; } = PlanSettings.DefaultRuns;

    /// <summary>Where the tax rules come from; the newest Dutch figures unless set.</summary>
    public TaxChoice TaxChoice { get; set; } = TaxChoice.Newest(Country.Netherlands);

    /// <summary>The tax rules every taxed calculation uses; the newest Dutch figures unless set.</summary>
    public TaxSystemData TaxRules { get; set; } = TaxDefaults.Rules();

    /// <summary>
    /// Whether <see cref="TaxRules"/> was changed since it was taken from <see cref="TaxChoice"/>: a page sets it on every
    /// change, and picking, saving or undoing clears it.
    /// </summary>
    public bool TaxRulesChanged { get; set; }

    /// <summary>
    /// Copies these settings into a page's settings: the start year, the currency, inflation, the random futures (with
    /// <see cref="PlanRuns"/> for a plan) and, for a page that can pay taxes, a copy of the tax rules. The loan takes the
    /// expected inflation as a fixed rate, as it only uses it for amounts in today's money.
    /// </summary>
    /// <param name="settings">A page's settings; it gets copies, so changing these settings later leaves it as it is.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public void ApplyTo(IEngineSettings settings) => throw new NotImplementedException();

    /// <summary>
    /// Checks the settings: the start year, the currency, inflation, the random futures and the plan's runs when they are
    /// included, where the rules come from, and every value of the tax rules (<see cref="TaxRulesChecks"/>).
    /// </summary>
    /// <returns>The problems; none when every calculation can use these settings.</returns>
    public IReadOnlyList<SettingsIssue> Check() => throw new NotImplementedException();
}
