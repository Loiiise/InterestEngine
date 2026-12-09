using System.Diagnostics;
using System.Globalization;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// What the program says on standard error while it works: warnings, the steps of <c>--verbose</c> each on its own line
/// with the time, and on a terminal one line of progress, updated in place and cleared at the end. <c>--quiet</c> leaves
/// out all but errors. Lines end in '\n' wherever they go.
/// </summary>
internal sealed class Status(ConsoleEnvironment environment, OutputOptions options) : IProgress<FuturesProgress>
{
    private readonly Stopwatch _sinceLine = Stopwatch.StartNew();
    private TimeSpan _lastStep = TimeSpan.Zero;
    private int _shownWidth;

    /// <summary>A warning: shown unless quiet.</summary>
    public void Warn(string line)
    {
        if (!options.Quiet)
        {
            Line(line);
        }
    }

    /// <summary>A step of <c>--verbose</c>.</summary>
    public void Step(string line)
    {
        if (options.Verbose)
        {
            Line(line);
        }
    }

    /// <summary>An error: always shown.</summary>
    public void Error(string line)
    {
        Clear();
        Line(line);
    }

    /// <summary>The random futures calculated so far: none until the futures start, after the scenarios.</summary>
    public int FuturesDone { get; private set; }

    /// <summary>Whether the random futures had started, after the scenarios.</summary>
    public bool FuturesStarted { get; private set; }

    /// <summary>Shows how far the random futures are: every second with <c>--verbose</c>, on a terminal in place.</summary>
    public void Report(FuturesProgress value)
    {
        FuturesStarted = true;
        FuturesDone = value.Done;
        if (options.Quiet)
        {
            return;
        }

        var done = value.Done >= value.Total;
        if (options.Verbose)
        {
            if (done)
            {
                Line($"Random futures: {Words.Count(value.Done)} of {Words.Count(value.Total)}, in {Words.Took(value.Elapsed)}");
            }
            else if (value.Elapsed - _lastStep >= TimeSpan.FromSeconds(1))
            {
                _lastStep = value.Elapsed;
                Line($"Random futures: {Words.Count(value.Done)} of {Words.Count(value.Total)}");
            }

            return;
        }

        if (!environment.ErrorIsTerminal || value.Elapsed < TimeSpan.FromSeconds(1) || done)
        {
            return;
        }

        if (_shownWidth > 0 && _sinceLine.Elapsed < TimeSpan.FromMilliseconds(100))
        {
            return;
        }

        _sinceLine.Restart();
        var left = value.Remaining is { } remaining ? $" · {Words.About(remaining)} left" : "";
        var text = $"Random futures: {Words.Count(value.Done)} of {Words.Count(value.Total)}{left}";
        environment.Error.Write('\r' + text.PadRight(_shownWidth));
        environment.Error.Flush();
        _shownWidth = text.Length;
    }

    /// <summary>Clears the line of progress, when one is shown.</summary>
    public void Clear()
    {
        if (_shownWidth > 0)
        {
            environment.Error.Write('\r' + new string(' ', _shownWidth) + '\r');
            environment.Error.Flush();
            _shownWidth = 0;
        }
    }

    private void Line(string line)
    {
        var time = options.Verbose ? environment.Time.GetLocalNow().ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " : "";
        environment.Error.Write(time + line + '\n');
        environment.Error.Flush();
    }
}

/// <summary>What a run will take before it starts: its time, by the Runner's estimate on this computer, and its memory.</summary>
internal static class Estimate
{
    /// <summary>The memory above which a run is announced: 1 GB.</summary>
    public const long Announced = 1_000_000_000;

    /// <summary>What a period's result of a path roughly takes, with the objects around its amounts.</summary>
    private const long BytesPerResult = 1_000;

    /// <summary>
    /// The memory a run needs: 32 bytes per figure per recorded period for each random future (the nominal and the real
    /// amount), and the paths kept for the files.
    /// </summary>
    public static long Memory(IEngineSettings settings, int figures)
    {
        var periods = (long)settings.PeriodsToCalculate();
        var perYear = PerYear(settings);
        var recorded = perYear == 1 || periods <= 10 * perYear ? periods : (periods / perYear) + (periods % perYear == 0 ? 0 : 1);
        var futures = Futures(settings);
        var paths = !settings.HasRanges() ? 1 : futures > 0 ? 4 : 3;
        return (futures * figures * recorded * 32) + (paths * periods * BytesPerResult);
    }

    /// <summary>How long the run will take on this computer, measuring it only when it could take long.</summary>
    public static TimeSpan Time(IEngineSettings settings, Func<double> deviceFactor)
    {
        // A run that is quick even on the slowest computer the Runner allows for doesn't need this one measured.
        return RunEstimate.For(settings, RunEstimate.HighestFactor) <= RunEstimate.QuickLimit
            ? RunEstimate.For(settings)
            : RunEstimate.For(settings, Math.Max(deviceFactor(), double.Epsilon));
    }

    /// <summary>The random futures a run calculates: none without a range.</summary>
    public static long Futures(IEngineSettings settings) =>
        settings.HasRanges() && settings.Scenarios.IncludeRandomRuns ? settings.Scenarios.Runs : 0;

    /// <summary>The length of a calculation in words: 30 years, 18 months.</summary>
    public static string Span(IEngineSettings settings)
    {
        var periods = (long)settings.PeriodsToCalculate();
        return PerYear(settings) == 1 ? Words.Years(periods) : Words.Duration(periods);
    }

    private static int PerYear(IEngineSettings settings) => settings switch
    {
        PensionSettings => 1,
        CompoundInterestSettings { Period: Core.Period.Year } => 1,
        LoanSettings { Period: Core.Period.Year } => 1,
        _ => 12,
    };
}
