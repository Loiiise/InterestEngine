using InterestEngine.Runner;
using InterestEngine.Web.Browser;
using InterestEngine.Web.Components.Forms;
using InterestEngine.Web.Components.Results;
using InterestEngine.Web.Localization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Pages;

/// <summary>
/// What every calculating page does the same way: it shows one engine of its kind from what this browser holds, the one it
/// showed last; switches, adds, copies, renames and deletes them with its picker; gives the one shown its shared settings
/// and the inflation and tax setting it names; checks it on every change, remembers it again, and runs its calculation
/// only when asked. Switching engines forgets the results, which wait for Calculate.
/// </summary>
/// <typeparam name="TSettings">The page's settings.</typeparam>
/// <typeparam name="TReport">The page's report.</typeparam>
public abstract class EnginePageBase<TSettings, TReport> : ComponentBase
    where TSettings : class, IEngineSettings
    where TReport : class
{
    private string _remembered = "";

    /// <summary>What this browser holds: every engine and the settings they name.</summary>
    [Inject] protected SettingsStore Store { get; set; } = null!;

    [Inject] protected DeviceSpeed Speed { get; set; } = null!;

    [Inject] protected IStringLocalizer<UiText> L { get; set; } = null!;

    [Inject] protected IStringLocalizer<ContentText> C { get; set; } = null!;

    /// <summary>The engine the page shows and edits, which is in <see cref="Store"/>'s list of its kind.</summary>
    protected TSettings Settings { get; private set; } = null!;

    /// <summary>The page's calculation.</summary>
    protected Calculation<TSettings, TReport> Calculation { get; private set; } = null!;

    /// <summary>The problems of the settings as they are, worked out before every render.</summary>
    protected IReadOnlyList<SettingsIssue> Issues { get; private set; } = [];

    /// <summary>The same problems, for the fields to find their own.</summary>
    protected IssueSet IssueSet { get; private set; } = IssueSet.None;

    /// <summary>Whether the results show amounts in today's money.</summary>
    protected bool Real { get; set; }

    /// <summary>The page's kind of engine.</summary>
    protected abstract EngineKind Kind { get; }

    /// <summary>The name of the page's kind of engine, which labels its picker.</summary>
    protected string KindName => SiteNames.Engine(L, Kind);

    /// <summary>What Delete asks before it deletes the engine shown.</summary>
    protected string DeleteQuestion =>
        L["Delete “{0}”? It can't be brought back, unless a file or link you exported holds it.", Settings.Name];

    /// <summary>The names of the page's engines, for its picker.</summary>
    protected IReadOnlyList<string> EngineNames => [.. Store.Here.Engines.Of(Kind).Select(engine => engine.Name)];

    /// <summary>
    /// What the engine shown is set to beyond the page, for the start of the summary of its advanced settings: its tax
    /// rules when it can pay taxes, its prices and its currency, such as "Germany 2025 · Dutch history · EUR".
    /// </summary>
    protected string Picks => string.Join(" · ", new[]
    {
        (Settings as ITaxedSettings)?.TaxSetting,
        Settings.InflationSetting,
        Settings.Currency.ToString(),
    }.OfType<string>());

    /// <summary>The page's worked example.</summary>
    protected abstract TSettings Example();

    /// <summary>Calculates the settings with the page's runner.</summary>
    protected abstract Task<TReport> RunAsync(
        TSettings settings, IProgress<RunProgress<TReport>> progress, RunnerOptions options, CancellationToken cancellationToken);

    /// <summary>The settings a report was calculated from, as JSON.</summary>
    protected abstract string SnapshotOf(TReport report);

    protected override void OnInitialized() => Show((TSettings)Store.Shown(Kind));

    /// <summary>Checks the settings; called at the top of the page's markup, so every render shows the problems of now.</summary>
    protected void Check()
    {
        Issues = Settings.Check();
        IssueSet = new IssueSet(Issues);
    }

    // Every change is remembered right away; the results never are.
    protected override void OnAfterRender(bool firstRender)
    {
        var json = RunnerJson.Serialize(Settings);
        if (json != _remembered)
        {
            Store.Save();
            _remembered = json;
        }
    }

    /// <summary>
    /// Puts the example back in place of the engine shown, keeping its name and the settings it names, and forgets the
    /// results that belonged to it.
    /// </summary>
    protected void Reset()
    {
        var example = Example();
        example.Name = Settings.Name;
        example.InflationSetting = Settings.InflationSetting;
        if (example is ITaxedSettings taxed && Settings is ITaxedSettings shown)
        {
            taxed.TaxSetting = shown.TaxSetting;
        }

        Store.Here.Engines.Swap(Settings, example);
        Store.Save();
        Show(example);
    }

    /// <summary>For a part of the page that changed the settings itself: the page draws again.</summary>
    protected void Changed()
    {
    }

    /// <summary>Shows another engine of the page's kind, by name.</summary>
    protected void Pick(string name)
    {
        if (Store.Here.Engines.Of(Kind).FirstOrDefault(engine => SettingsNames.Same(engine.Name, name)) is TSettings engine)
        {
            Show(engine);
        }
    }

    /// <summary>Adds the page's example as a new engine, named after the page, and shows it.</summary>
    protected void AddEngine()
    {
        var engine = (TSettings)Store.Here.AddEngine(Kind);
        Store.Save();
        Show(engine);
    }

    /// <summary>Copies the engine shown, under its name with the next number, and shows the copy.</summary>
    protected void CopyEngine()
    {
        var copy = Store.Here.Copy(SettingsItem.Engine(Settings));
        Store.Save();
        Pick(copy.Name!);
    }

    /// <summary>Renames the engine shown, when the name is fine; the problems of the name otherwise.</summary>
    protected IReadOnlyList<SettingsIssue> RenameEngine(string name)
    {
        var issues = Store.Here.CheckName(SettingsParts.Of(Kind), name, except: Settings.Name);
        if (issues.Count == 0)
        {
            Store.Here.Rename(SettingsItem.Engine(Settings), name);
            Store.Save();
            Store.Show(Settings);
        }

        return issues;
    }

    /// <summary>Deletes the engine shown, which isn't the last of its kind, and shows the first.</summary>
    protected void DeleteEngine()
    {
        Store.Here.Remove(SettingsItem.Engine(Settings));
        Store.Save();
        Show((TSettings)Store.Here.Engines.Of(Kind)[0]);
    }

    /// <summary>
    /// Turns random futures on, from the results: on the Settings page, so for every engine. The results then wait for
    /// Recalculate, with its estimate.
    /// </summary>
    protected void TryFutures()
    {
        Store.General.IncludeRandomRuns = true;
        Store.ApplyAll();
        Store.Save();
    }

    /// <summary>Makes an engine the one the page shows, with its settings, and forgets the results of the one before.</summary>
    private void Show(TSettings engine)
    {
        Settings = engine;
        Store.Here.Apply(Settings);
        Store.Show(Settings);
        if (Calculation is null)
        {
            Calculation = new Calculation<TSettings, TReport>(RunAsync, SnapshotOf, Speed) { Settings = Settings };
        }
        else
        {
            Calculation.Settings = Settings;
            Calculation.Forget();
        }

        _remembered = RunnerJson.Serialize(Settings);
    }
}
