using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// What the settings of every engine page have in common. Settings are the plain values a page edits: mutable so a form
/// can bind to them, remembered by the browser as JSON (<see cref="RunnerJson"/>), checked before any engine sees them
/// (<see cref="Check"/>), and turned into the engine's own options by the runner.
/// </summary>
public interface IEngineSettings : ISettings
{
    /// <summary>The engine these settings are for.</summary>
    EngineKind Engine { get; }

    /// <summary>
    /// The name, unique among the engines of a settings file (<see cref="SettingsFile.Engines"/>); the page's name in English
    /// unless set.
    /// </summary>
    string Name { get; set; }

    /// <summary>
    /// The name of the inflation setting it uses (<see cref="SettingsFile.InflationSettings"/>); <see langword="null"/> when
    /// it names none. The values come in with <see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/>.
    /// </summary>
    string? InflationSetting { get; set; }

    /// <summary>The calendar year of the first year of the calculation. It labels the years and starts the taxes.</summary>
    int StartYear { get; set; }

    /// <summary>The currency of every amount: the engine's own, written in a settings file.</summary>
    Currency Currency { get; set; }

    /// <summary>Inflation per year, as a range or a fixed rate.</summary>
    RateSetting Inflation { get; set; }

    /// <summary>Whether, and how, the random runs are calculated when a rate is a range.</summary>
    ScenarioSettings Scenarios { get; set; }

    /// <summary>
    /// Whether any rate is a range. Then the calculation takes the three scenarios, and the random runs when
    /// <see cref="ScenarioSettings.IncludeRandomRuns"/>; otherwise it is one path.
    /// </summary>
    bool HasRanges();

    /// <summary>Whether the calculation pays taxes, which makes it slower (see <see cref="RunEstimate"/>).</summary>
    bool IsTaxed();

    /// <summary>The number of periods to calculate: months or years, as the engine runs.</summary>
    int PeriodsToCalculate();

    /// <summary>
    /// Checks the settings, every rule the engine would reject included, and returns the problems found. An empty list
    /// means the settings can be calculated.
    /// </summary>
    /// <param name="limits">
    /// Whether to check the limits against typing errors as well (<see cref="SettingsLimits"/>, <see cref="RateSetting.Highest"/>,
    /// <see cref="ScenarioSettings.MaximumRuns"/>), which go further than the engines. A front end that warns about a long
    /// calculation instead, such as the console app, leaves them out: then a calendar year only has to be at least 1, and
    /// the engines' own rules are all still checked.
    /// </param>
    /// <param name="bands">
    /// The bands the calculation will measure besides the standard ones (<see cref="RunnerOptions.Bands"/>). With random runs,
    /// there must be enough of them for the widest band and for the standard ones (<see cref="Band.FewestRuns"/>): a rule,
    /// checked with or without <paramref name="limits"/>.
    /// </param>
    IReadOnlyList<SettingsIssue> Check(bool limits = true, IReadOnlyList<Band>? bands = null);
}
