using InterestEngine.Runner;
using InterestEngine.Web.Browser;
using InterestEngine.Web.Components.Forms;
using InterestEngine.Web.Components.Results;
using InterestEngine.Web.Localization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Pages;

/// <summary>
/// What every calculating page does the same way: it starts from the settings this browser remembers (or the example),
/// takes over what the Settings page sets for every page, checks them on every change, remembers them again, and runs
/// its calculation only when asked.
/// </summary>
/// <typeparam name="TSettings">The page's settings.</typeparam>
/// <typeparam name="TReport">The page's report.</typeparam>
public abstract class EnginePageBase<TSettings, TReport> : ComponentBase
    where TSettings : class, IEngineSettings
    where TReport : class
{
    private string _remembered = "";

    [Inject] protected SettingsStore Store { get; set; } = null!;

    [Inject] protected DeviceSpeed Speed { get; set; } = null!;

    /// <summary>What the Settings page sets for every page.</summary>
    [Inject] protected SharedSettings Shared { get; set; } = null!;

    [Inject] protected IStringLocalizer<UiText> L { get; set; } = null!;

    [Inject] protected IStringLocalizer<ContentText> C { get; set; } = null!;

    /// <summary>The settings the page edits.</summary>
    protected TSettings Settings { get; private set; } = null!;

    /// <summary>The page's calculation.</summary>
    protected Calculation<TSettings, TReport> Calculation { get; private set; } = null!;

    /// <summary>The problems of the settings as they are, worked out before every render.</summary>
    protected IReadOnlyList<SettingsIssue> Issues { get; private set; } = [];

    /// <summary>The same problems, for the fields to find their own.</summary>
    protected IssueSet IssueSet { get; private set; } = IssueSet.None;

    /// <summary>Whether the results show amounts in today's money.</summary>
    protected bool Real { get; set; }

    /// <summary>The key the page remembers its settings under, such as <c>mortgage</c>.</summary>
    protected abstract string Key { get; }

    /// <summary>The page's worked example.</summary>
    protected abstract TSettings Example();

    /// <summary>Calculates the settings with the page's runner.</summary>
    protected abstract Task<TReport> RunAsync(
        TSettings settings, IProgress<RunProgress<TReport>> progress, RunnerOptions options, CancellationToken cancellationToken);

    /// <summary>The settings a report was calculated from, as JSON.</summary>
    protected abstract string SnapshotOf(TReport report);

    protected override void OnInitialized()
    {
        Settings = Store.Load(Key, Example);
        Shared.General.ApplyTo(Settings);
        Calculation = new Calculation<TSettings, TReport>(RunAsync, SnapshotOf, Speed) { Settings = Settings };
        _remembered = RunnerJson.Serialize(Settings);
    }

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
            Store.Save(Key, Settings);
            _remembered = json;
        }
    }

    /// <summary>Puts the example back, and forgets the results that belonged to the old settings.</summary>
    protected void Reset()
    {
        Settings = Example();
        Shared.General.ApplyTo(Settings);
        Calculation.Settings = Settings;
        Calculation.Forget();
    }

    /// <summary>For a part of the page that changed the settings itself: the page draws again.</summary>
    protected void Changed()
    {
    }

    /// <summary>
    /// Turns random futures on, from the results: on the Settings page, so for every page. The results then wait for
    /// Recalculate, with its estimate.
    /// </summary>
    protected void TryFutures()
    {
        Shared.General.Scenarios.IncludeRandomRuns = true;
        Shared.Save();
        Shared.General.ApplyTo(Settings);
    }
}
