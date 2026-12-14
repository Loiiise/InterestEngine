using InterestEngine.Core;
using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The settings every calculation shares, which the Settings page edits: the tax rules, how prices rise, the random
/// futures, the start year and the currency, and the history the rates are suggested from. <see cref="ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/> copies
/// them into a page's settings before it checks or calculates them; the history it leaves, as it changes no calculation.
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
    /// Inflation per year, as a range: what the Dutch history of every year suggests unless set (see
    /// <see cref="RateSuggestions.Inflation"/>). The loan, which only uses it for amounts in today's money, takes the
    /// expected rate.
    /// </summary>
    public RateSetting Inflation { get; set; } = HistoryDefaults.Inflation();

    /// <summary>
    /// Whether, and how, a calculation with a range takes random futures. <see cref="ScenarioSettings.Runs"/> is the number
    /// for a calculator; the plan takes <see cref="PlanRuns"/>.
    /// </summary>
    public ScenarioSettings Scenarios { get; set; } = new();

    /// <summary>
    /// Whether a calculation with a range takes random futures as well as its three cases; off unless set. How the rates
    /// move in them is each inflation setting's (<see cref="InflationSetting.Movement"/>).
    /// </summary>
    public bool IncludeRandomRuns { get; set; }

    /// <summary>
    /// The random futures a calculator takes, from 100 (<see cref="Band.FewestRuns"/>) to
    /// <see cref="ScenarioSettings.MaximumRuns"/>; the plan takes <see cref="PlanRuns"/>. 1,000 unless set.
    /// </summary>
    public int Runs { get; set; } = RandomScenarioOptions.DefaultRuns;

    /// <summary>The seed of the random futures, so the same settings give the same futures; 42 unless set.</summary>
    public int Seed { get; set; } = ScenarioSettings.DefaultSeed;

    /// <summary>
    /// The random futures a plan takes, from 100 (<see cref="Band.FewestRuns"/>) to <see cref="ScenarioSettings.MaximumRuns"/>:
    /// fewer than a calculator, as a plan month costs as much as several periods of an engine.
    /// <see cref="PlanSettings.DefaultRuns"/> unless set.
    /// </summary>
    public int PlanRuns { get; set; } = PlanSettings.DefaultRuns;

    /// <summary>Where the tax rules come from; the newest Dutch figures unless set.</summary>
    public TaxChoice TaxChoice { get; set; } = TaxChoice.Newest(Country.Netherlands);

    /// <summary>The tax rules every taxed calculation uses; the newest Dutch figures unless set.</summary>
    public TaxSystemData TaxRules { get; set; } = TaxDefaults.Rules();

    /// <summary>
    /// The history the rates are suggested from: the Netherlands over all its years unless set. Only the suggestions a page
    /// shows next to its rates use it, so <see cref="ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/> doesn't copy it.
    /// </summary>
    public HistoryChoice History { get; set; } = new();

    /// <summary>
    /// Whether <see cref="TaxRules"/> was changed since it was taken from <see cref="TaxChoice"/>: a page sets it on every
    /// change, and picking, saving or undoing clears it.
    /// </summary>
    public bool TaxRulesChanged { get; set; }

    /// <summary>
    /// The settings of a page that <see cref="ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/> sets, by the names of their properties. A settings file leaves them
    /// out of every page (<see cref="SettingsFile"/>), as a page takes them over again when it opens; this list keeps the
    /// two in step.
    /// </summary>
    internal static IReadOnlyList<string> AppliedProperties { get; } =
    [
        nameof(IEngineSettings.StartYear),
        nameof(IEngineSettings.Currency),
        nameof(IEngineSettings.Inflation),
        nameof(IEngineSettings.Scenarios),
        nameof(ITaxedSettings.TaxRules),
    ];

    /// <summary>
    /// Copies these settings into a page's settings: the start year, the currency, inflation, the random futures (with
    /// <see cref="PlanRuns"/> for a plan) and, for a page that can pay taxes, a copy of the tax rules. The loan takes the
    /// expected inflation as a fixed rate, as it only uses it for amounts in today's money.
    /// </summary>
    /// <param name="settings">A page's settings; it gets copies, so changing these settings later leaves it as it is.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public void ApplyTo(IEngineSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.StartYear = StartYear;
        settings.Currency = Currency;
        settings.Inflation = settings is LoanSettings
            ? new RateSetting { Minimum = Inflation.Expected, Maximum = Inflation.Expected }
            : new RateSetting { Minimum = Inflation.Minimum, Maximum = Inflation.Maximum };
        settings.Scenarios = new ScenarioSettings
        {
            IncludeRandomRuns = Scenarios.IncludeRandomRuns,
            Runs = settings is PlanSettings ? PlanRuns : Scenarios.Runs,
            Seed = Scenarios.Seed,
            Movement = Scenarios.Movement,
            Correlation = Scenarios.Correlation,
            Persistence = Scenarios.Persistence,
        };
        if (settings is ITaxedSettings taxed)
        {
            taxed.TaxRules = TaxRules?.Copy()!;
        }
    }

    /// <summary>
    /// Copies these settings into an engine's settings, with the inflation setting and the tax setting it uses: the start
    /// year and the random futures (with <see cref="PlanRuns"/> for a plan), how prices rise and how the rates move, and,
    /// for an engine that can pay taxes, a copy of the tax rules. The loan takes the expected inflation as a fixed rate, as
    /// it only uses it for amounts in today's money. The currency is the engine's own, and the history changes no
    /// calculation, so neither is copied.
    /// </summary>
    /// <param name="settings">An engine's settings; it gets copies, so changing these settings later leaves it as it is.</param>
    /// <param name="inflation">The inflation setting; <see langword="null"/> leaves the engine's inflation and movement as they are.</param>
    /// <param name="tax">The tax setting; <see langword="null"/> leaves the engine's tax rules as they are.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public void ApplyTo(IEngineSettings settings, InflationSetting? inflation, TaxSetting? tax) =>
        throw new NotImplementedException();

    /// <summary>
    /// Checks the settings: the start year, the currency, inflation, the random futures and the plan's runs when they are
    /// included, where the rules come from, every value of the tax rules (<see cref="TaxRulesChecks"/>), and the history
    /// the rates are suggested from (<see cref="HistoryChoice.Check"/>).
    /// </summary>
    /// <returns>The problems; none when every calculation can use these settings.</returns>
    public IReadOnlyList<SettingsIssue> Check()
    {
        var issues = new List<SettingsIssue>();
        Checks.Year(issues, nameof(StartYear), StartYear);
        Checks.Defined(issues, nameof(Currency), Currency);
        issues.AddRange(Inflation.Check(nameof(Inflation)));
        issues.AddRange(Scenarios.Check(nameof(Scenarios)));
        if (Scenarios.IncludeRandomRuns)
        {
            ScenarioSettings.CheckRuns(issues, nameof(PlanRuns), PlanRuns, Band.FewestRuns(), limits: true);
        }

        CheckTaxChoice(issues);
        issues.AddRange(TaxRulesChecks.Check(TaxRules, nameof(TaxRules)));
        if (History is null)
        {
            issues.Add(new SettingsIssue(nameof(History), IssueKind.Required));
        }
        else
        {
            issues.AddRange(History.Check(nameof(History)));
        }

        return issues;
    }

    /// <summary>
    /// Where the rules come from: a defined kind; for a country, one with figures, and a year from its first figures up to
    /// <see cref="SettingsLimits.LastYear"/>; for a preset of one's own, a name. What a kind doesn't use isn't checked.
    /// </summary>
    private void CheckTaxChoice(List<SettingsIssue> issues)
    {
        if (TaxChoice is not { } choice)
        {
            issues.Add(new SettingsIssue(nameof(TaxChoice), IssueKind.Required));
            return;
        }

        switch (choice.Kind)
        {
            case TaxChoiceKind.Country when !Enum.IsDefined(choice.Country):
                issues.Add(new SettingsIssue($"{nameof(TaxChoice)}.{nameof(TaxChoice.Country)}", IssueKind.NotDefined));
                break;
            case TaxChoiceKind.Country:
                var years = TaxSystemPresets.Years(choice.Country);
                if (years.Count == 0)
                {
                    issues.Add(new SettingsIssue($"{nameof(TaxChoice)}.{nameof(TaxChoice.Country)}", IssueKind.UnknownReference));
                }
                else if (choice.Year is { } year)
                {
                    Checks.Between(issues, $"{nameof(TaxChoice)}.{nameof(TaxChoice.Year)}", year, years[0], SettingsLimits.LastYear);
                }

                break;
            case TaxChoiceKind.Own when string.IsNullOrWhiteSpace(choice.Name):
                issues.Add(new SettingsIssue($"{nameof(TaxChoice)}.{nameof(TaxChoice.Name)}", IssueKind.Required));
                break;
            case TaxChoiceKind.Own or TaxChoiceKind.Blank:
                break;
            default:
                issues.Add(new SettingsIssue($"{nameof(TaxChoice)}.{nameof(TaxChoice.Kind)}", IssueKind.NotDefined));
                break;
        }
    }
}
