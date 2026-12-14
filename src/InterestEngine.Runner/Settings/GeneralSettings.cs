using InterestEngine.Core;
using InterestEngine.Data;

namespace InterestEngine.Runner;

/// <summary>
/// The settings every engine shares, which the Settings page edits: the start year, the random futures (whether there are
/// any, how many and their seed) and the history the rates are suggested from. <see cref="ApplyTo"/> copies them, with an
/// engine's inflation setting and tax setting, into the engine's settings before it checks or calculates them; the history
/// it leaves, as it changes no calculation.
/// </summary>
/// <remarks>
/// Copying them in keeps every engine's settings a whole description of its calculation: the runners, the estimate and the
/// reports work as they did, and a report's snapshot tells when a change of the shared settings put its results out of
/// date. How prices rise and how the rates move belong to the inflation settings (<see cref="InflationSetting"/>), and the
/// tax rules to the tax settings (<see cref="TaxSetting"/>), so a settings file can hold several of each.
/// </remarks>
public sealed class GeneralSettings : ISettings
{
    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <summary>The calendar year the calculations start in; it labels the years and starts the taxes. 2026 unless set.</summary>
    public int StartYear { get; set; } = 2026;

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

    /// <summary>
    /// The history the rates are suggested from: the Netherlands over all its years unless set. Only the suggestions a page
    /// shows next to its rates use it, so <see cref="ApplyTo"/> doesn't copy it.
    /// </summary>
    public HistoryChoice History { get; set; } = new();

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
    public void ApplyTo(IEngineSettings settings, InflationSetting? inflation, TaxSetting? tax)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var before = settings.Scenarios ?? new ScenarioSettings();
        settings.StartYear = StartYear;
        settings.Scenarios = new ScenarioSettings
        {
            IncludeRandomRuns = IncludeRandomRuns,
            Runs = settings is PlanSettings ? PlanRuns : Runs,
            Seed = Seed,
            Movement = inflation?.Movement ?? before.Movement,
            Correlation = inflation?.Correlation ?? before.Correlation,
            Persistence = inflation?.Persistence ?? before.Persistence,
        };
        if (inflation?.Inflation is { } range)
        {
            settings.Inflation = settings is LoanSettings
                ? new RateSetting { Minimum = range.Expected, Maximum = range.Expected }
                : new RateSetting { Minimum = range.Minimum, Maximum = range.Maximum };
        }

        if (tax?.Rules is { } rules && settings is ITaxedSettings taxed)
        {
            taxed.TaxRules = rules.Copy();
        }
    }

    /// <summary>
    /// Checks the settings: the start year, the numbers of random futures when they are included, and the history the rates
    /// are suggested from (<see cref="HistoryChoice.Check"/>).
    /// </summary>
    /// <returns>The problems; none when every engine can use these settings.</returns>
    public IReadOnlyList<SettingsIssue> Check()
    {
        var issues = new List<SettingsIssue>();
        Checks.Year(issues, nameof(StartYear), StartYear);
        if (IncludeRandomRuns)
        {
            ScenarioSettings.CheckRuns(issues, nameof(Runs), Runs, Band.FewestRuns(), limits: true);
            ScenarioSettings.CheckRuns(issues, nameof(PlanRuns), PlanRuns, Band.FewestRuns(), limits: true);
        }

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
}
