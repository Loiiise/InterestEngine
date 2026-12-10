using System.Diagnostics;
using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// The calculators of one engine for one calculation: the plain one for fixed rates, one per scenario, and the scenario
/// calculator whose random runs the runner takes one at a time, made only when the random runs are included.
/// </summary>
internal sealed record EngineCalculators<TResult>(
    Func<IInterestEngine<TResult>> Fixed,
    Func<Scenario, IInterestEngine<TResult>> ForScenario,
    Func<ScenarioInterestEngine<TResult>> WithRandomRuns)
    where TResult : PeriodResult;

/// <summary>How a page is calculated, whatever the engine. Each engine's runner gives it its calculators and report.</summary>
internal static class ScenarioRunner
{
    /// <summary>Checks and copies the settings, calculates them, and builds the engine's report.</summary>
    /// <remarks>
    /// <paramref name="recordRun"/> gets every random run, numbered from 0, before it is dropped: for what a report keeps
    /// of each run beyond its figures. A report made after <c>n</c> runs (<see cref="ScenarioReport{TResult}.Runs"/>)
    /// covers the first <c>n</c> of them.
    /// </remarks>
    public static async Task<TReport> RunAsync<TSettings, TResult, TReport>(
        TSettings settings,
        Func<TSettings, EngineCalculators<TResult>> calculators,
        Func<TSettings, decimal> startingAmount,
        Func<TSettings, Period> period,
        IReadOnlyList<Figure<TResult>> figures,
        Func<TSettings, string, ScenarioReport<TResult>, TReport> createReport,
        IProgress<RunProgress<TReport>>? progress,
        RunnerOptions? options,
        CancellationToken cancellationToken,
        Action<int, IReadOnlyList<TResult>>? recordRun = null)
        where TSettings : class, IEngineSettings
        where TResult : PeriodResult
        where TReport : class
    {
        ArgumentNullException.ThrowIfNull(settings);
        options ??= new RunnerOptions();
        var bands = Band.Measured(options.Bands);
        var issues = settings.Check(options.CheckLimits, options.Bands);
        if (issues.Count > 0)
        {
            throw new InvalidSettingsException(issues);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var elapsed = Stopwatch.StartNew();

        // The calculation works on a copy, so the page may change its settings while it runs.
        var snapshot = RunnerJson.Serialize(settings);
        var copy = RunnerJson.Deserialize<TSettings>(snapshot);
        var engines = calculators(copy);
        var start = startingAmount(copy);
        var periods = copy.PeriodsToCalculate();
        var recorded = RecordedPeriods(period(copy), periods);

        if (!copy.HasRanges())
        {
            var path = engines.Fixed().CalculatePeriods(start, periods);
            return createReport(copy, snapshot, new ScenarioReport<TResult>
            {
                HasRanges = false,
                Seed = copy.Scenarios.Seed,
                Average = path,
                RecordedPeriods = recorded,
                MeasuredBands = bands,
                BandsByFigure = BandsOf(figures, recorded, path, bands),
            });
        }

        var minimum = engines.ForScenario(Scenario.Minimum).CalculatePeriods(start, periods);
        var maximum = engines.ForScenario(Scenario.Maximum).CalculatePeriods(start, periods);
        var average = engines.ForScenario(Scenario.Average).CalculatePeriods(start, periods);
        if (!copy.Scenarios.IncludeRandomRuns)
        {
            // Without random runs there is no spread to measure: every band is the average scenario's value, and a page
            // shows the minimum and maximum scenarios as the range.
            return createReport(copy, snapshot, new ScenarioReport<TResult>
            {
                HasRanges = true,
                Seed = copy.Scenarios.Seed,
                Average = average,
                Minimum = minimum,
                Maximum = maximum,
                RecordedPeriods = recorded,
                MeasuredBands = bands,
                BandsByFigure = BandsOf(figures, recorded, average, bands),
            });
        }

        var runs = copy.Scenarios.Runs;
        var recorder = new FigureRecorder<TResult>(figures, recorded, runs, bands);
        IReadOnlyList<TResult>? example = null;

        ScenarioReport<TResult> ReportOf(int runsDone) => new()
        {
            HasRanges = true,
            Runs = runsDone,
            Seed = copy.Scenarios.Seed,
            Average = average,
            Minimum = minimum,
            Maximum = maximum,
            ExampleRun = example,
            RecordedPeriods = recorded,
            MeasuredBands = bands,
            BandsByFigure = recorder.Bands(runsDone),
        };

        var sinceYield = Stopwatch.StartNew();
        var lastProvisional = TimeSpan.Zero;
        var done = 0;
        using var randomRuns = engines.WithRandomRuns().CalculateRandomRuns(start, periods).GetEnumerator();
        while (true)
        {
            // A run starts only when it is asked for, so a cancellation stops before the next run.
            cancellationToken.ThrowIfCancellationRequested();
            if (!randomRuns.MoveNext())
            {
                break;
            }

            var run = randomRuns.Current;
            example ??= run;
            recorder.Record(done, run);
            recordRun?.Invoke(done, run);
            done++;

            if (progress is not null)
            {
                TReport? provisional = null;
                if (options.ProvisionalInterval != Timeout.InfiniteTimeSpan
                    && elapsed.Elapsed - lastProvisional >= options.ProvisionalInterval)
                {
                    provisional = createReport(copy, snapshot, ReportOf(done));
                    lastProvisional = elapsed.Elapsed;
                }

                progress.Report(new RunProgress<TReport>(done, runs, elapsed.Elapsed, provisional));
            }

            if (sinceYield.Elapsed >= options.YieldInterval)
            {
                await Task.Yield();
                sinceYield.Restart();
            }
        }

        return createReport(copy, snapshot, ReportOf(done));
    }

    /// <summary>The bands of one path: the median and every band's edges are its value at every recorded period.</summary>
    private static IReadOnlyDictionary<string, IReadOnlyList<AmountPercentiles>> BandsOf<TResult>(
        IReadOnlyList<Figure<TResult>> figures, IReadOnlyList<int> recorded, IReadOnlyList<TResult> path, IReadOnlyList<Band> bands)
        where TResult : PeriodResult =>
        figures.ToDictionary(
            figure => figure.Name,
            figure => (IReadOnlyList<AmountPercentiles>)
                [.. recorded.Select(period => AmountPercentiles.Single(figure.Value(path[period - 1]), bands))]);

    /// <summary>
    /// The periods at which the bands are recorded: every period of a yearly engine or of a monthly calculation of ten
    /// years or less, and every year end otherwise, the last period always included.
    /// </summary>
    internal static IReadOnlyList<int> RecordedPeriods(Period period, int periods)
    {
        var perYear = period.PeriodsPerYear();
        if (perYear == 1 || periods <= 10 * perYear)
        {
            return [.. Enumerable.Range(1, periods)];
        }

        var recorded = new List<int>();
        for (var yearEnd = perYear; yearEnd <= periods; yearEnd += perYear)
        {
            recorded.Add(yearEnd);
        }

        if (recorded[^1] != periods)
        {
            recorded.Add(periods);
        }

        return recorded;
    }
}

/// <summary>
/// Keeps the recorded figures of every random run, nominal and real, so the runs themselves can be dropped: one value per
/// figure, recorded period and run.
/// </summary>
internal sealed class FigureRecorder<TResult>
    where TResult : PeriodResult
{
    private readonly IReadOnlyList<Figure<TResult>> _figures;
    private readonly IReadOnlyList<int> _periods;
    private readonly IReadOnlyList<Band> _bands;
    private readonly decimal[][][] _nominal;
    private readonly decimal[][][] _real;

    /// <param name="figures">The figures to record.</param>
    /// <param name="periods">The periods to record them at.</param>
    /// <param name="runs">The number of random runs.</param>
    /// <param name="bands">The bands to measure (<see cref="Band.Measured"/>).</param>
    public FigureRecorder(IReadOnlyList<Figure<TResult>> figures, IReadOnlyList<int> periods, int runs, IReadOnlyList<Band> bands)
    {
        _figures = figures;
        _periods = periods;
        _bands = bands;
        _nominal = Allocate(figures.Count, periods.Count, runs);
        _real = Allocate(figures.Count, periods.Count, runs);
    }

    /// <summary>Records the figures of one run.</summary>
    public void Record(int run, IReadOnlyList<TResult> results)
    {
        for (var figure = 0; figure < _figures.Count; figure++)
        {
            for (var point = 0; point < _periods.Count; point++)
            {
                var amount = _figures[figure].Value(results[_periods[point] - 1]);
                _nominal[figure][point][run] = amount.Nominal;
                _real[figure][point][run] = amount.Real;
            }
        }
    }

    /// <summary>The bands of every figure over the first runs.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<AmountPercentiles>> Bands(int runs)
    {
        var bands = new Dictionary<string, IReadOnlyList<AmountPercentiles>>();
        for (var figure = 0; figure < _figures.Count; figure++)
        {
            var points = new AmountPercentiles[_periods.Count];
            for (var point = 0; point < points.Length; point++)
            {
                points[point] = new AmountPercentiles(
                    Percentiles.Of(new Distribution(_nominal[figure][point].Take(runs)), _bands),
                    Percentiles.Of(new Distribution(_real[figure][point].Take(runs)), _bands));
            }

            bands[_figures[figure].Name] = points;
        }

        return bands;
    }

    private static decimal[][][] Allocate(int figures, int points, int runs)
    {
        var values = new decimal[figures][][];
        for (var figure = 0; figure < figures; figure++)
        {
            values[figure] = new decimal[points][];
            for (var point = 0; point < points; point++)
            {
                values[figure][point] = new decimal[runs];
            }
        }

        return values;
    }
}
