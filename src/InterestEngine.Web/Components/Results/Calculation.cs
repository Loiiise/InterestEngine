using System.Diagnostics;
using InterestEngine.Runner;
using InterestEngine.Web.Browser;

namespace InterestEngine.Web.Components.Results;

/// <summary>Where a page's calculation stands.</summary>
public enum CalculationPhase
{
    /// <summary>Not calculated yet: the page waits for Calculate.</summary>
    Idle,

    /// <summary>Calculating; a provisional report may already show.</summary>
    Running,

    /// <summary>The results belong to the settings as they are.</summary>
    Done,

    /// <summary>The settings changed after the results were calculated: they show dimmed, and the button says Recalculate.</summary>
    Stale,

    /// <summary>A setting needs attention, so nothing can be calculated.</summary>
    Invalid,
}

/// <summary>
/// One page's calculation: it runs only when asked, reports progress and provisional results, can be cancelled, and
/// tells whether its results still belong to the settings. The results panel and the plan's rail both show it.
/// </summary>
/// <typeparam name="TSettings">The page's settings.</typeparam>
/// <typeparam name="TReport">The page's report.</typeparam>
public sealed class Calculation<TSettings, TReport>(
    Func<TSettings, IProgress<RunProgress<TReport>>, RunnerOptions, CancellationToken, Task<TReport>> run,
    Func<TReport, string> snapshotOf,
    DeviceSpeed speed)
    where TSettings : class, IEngineSettings
    where TReport : class
{
    // Redrawing on every run would cost more than the runs themselves; ten times a second is plenty for a progress bar.
    private static readonly TimeSpan RedrawInterval = TimeSpan.FromMilliseconds(100);

    private CancellationTokenSource? _cancellation;

    /// <summary>The settings as the page edits them; replaced when the page resets them to its example.</summary>
    public TSettings Settings { get; set; } = null!;

    /// <summary>The last finished report; <see langword="null"/> before the first.</summary>
    public TReport? Report { get; private set; }

    /// <summary>The report of the runs done so far, while calculating.</summary>
    public TReport? Provisional { get; private set; }

    /// <summary>The progress of the calculation under way.</summary>
    public RunProgress<TReport>? Progress { get; private set; }

    /// <summary>Whether a calculation is under way.</summary>
    public bool Running { get; private set; }

    /// <summary>How long the last calculation took.</summary>
    public TimeSpan Took { get; private set; }

    /// <summary>What an engine rejected that the checks didn't catch, in the engine's own (English) words.</summary>
    public string? Error { get; private set; }

    /// <summary>The report to show: the provisional one while calculating, else the last one.</summary>
    public TReport? Shown => Provisional ?? Report;

    /// <summary>Raised whenever any of it changes, for the parts of the page that show it.</summary>
    public event Action? Changed;

    /// <summary>Where it stands, given the problems the settings have now.</summary>
    public CalculationPhase PhaseFor(IReadOnlyCollection<SettingsIssue> issues) =>
        Running ? CalculationPhase.Running
        : issues.Count > 0 ? CalculationPhase.Invalid
        : Report is null ? CalculationPhase.Idle
        : IsStale ? CalculationPhase.Stale
        : CalculationPhase.Done;

    /// <summary>Whether the last results were calculated from other settings than the current ones.</summary>
    public bool IsStale => Report is { } report && snapshotOf(report) != RunnerJson.Serialize(Settings);

    /// <summary>The estimate for the settings as they are, corrected for this device.</summary>
    public TimeSpan Estimate() => RunEstimate.For(Settings, speed.Factor);

    /// <summary>Calculates, or cancels the calculation under way.</summary>
    public async Task CalculateOrCancelAsync()
    {
        if (Running)
        {
            _cancellation?.Cancel();
            return;
        }

        if (Settings.Check().Count > 0)
        {
            return;
        }

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        Running = true;
        Error = null;
        Progress = null;
        Provisional = null;
        Changed?.Invoke();

        // What this device's speed is measured against: the settings may change while it runs.
        var calculated = RunnerJson.Deserialize<TSettings>(RunnerJson.Serialize(Settings));
        var estimate = RunEstimate.For(calculated);
        var watch = speed.Start();
        var sink = new ProgressSink(this);
        try
        {
            // Let the button turn into Cancel before the first run starts; the time is the calculation's own.
            await Task.Yield();
            var elapsed = Stopwatch.StartNew();
            Report = await run(Settings, sink, new RunnerOptions(), cancellation.Token);
            Took = elapsed.Elapsed;

            // Only random futures measure the device: they're what makes a calculation long, and a period of a random
            // future costs more than one of the three cases, which would make the next long estimate too short.
            if (calculated.HasRanges() && calculated.Scenarios.IncludeRandomRuns)
            {
                speed.Finished(watch, estimate, Took);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelled: whatever was shown before stays, and the futures done still tell how fast this device is.
            speed.Cancelled(watch, calculated, Progress);
        }
        catch (InvalidSettingsException)
        {
            // A setting changed into a problem at the last moment; the checks show it.
        }
        catch (ArgumentException exception)
        {
            Error = exception.Message;
        }
        finally
        {
            Running = false;
            Provisional = null;
            Progress = null;
            _cancellation = null;
            Changed?.Invoke();
        }
    }

    /// <summary>Forgets the results, when the settings are reset to the example.</summary>
    public void Forget()
    {
        _cancellation?.Cancel();
        Report = null;
        Error = null;
        Changed?.Invoke();
    }

    private sealed class ProgressSink(Calculation<TSettings, TReport> calculation) : IProgress<RunProgress<TReport>>
    {
        private readonly Stopwatch _sinceRedraw = Stopwatch.StartNew();

        public void Report(RunProgress<TReport> value)
        {
            calculation.Progress = value;
            if (value.Provisional is { } provisional)
            {
                calculation.Provisional = provisional;
            }

            if (value.Provisional is not null || _sinceRedraw.Elapsed >= RedrawInterval)
            {
                _sinceRedraw.Restart();
                calculation.Changed?.Invoke();
            }
        }
    }
}
