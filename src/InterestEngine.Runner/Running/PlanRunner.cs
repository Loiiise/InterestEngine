using InterestEngine.Core;
using InterestEngine.Plan;

namespace InterestEngine.Runner;

/// <summary>Calculates the plan page, the way <see cref="CompoundInterestRunner"/> calculates an engine page.</summary>
/// <remarks>
/// With fixed rates it calculates one path with the plan calculator. With a range it calculates the minimum, maximum and
/// average scenarios in full, then, when <see cref="ScenarioSettings.IncludeRandomRuns"/>, the random runs one at a time,
/// seeded with <see cref="ScenarioSettings.Seed"/>: the runs of <see cref="Plan.ScenarioPlanCalculator"/>. Of every run it
/// keeps net worth at the recorded periods, the month each milestone is reached in, and the run's total taxes.
/// </remarks>
public static class PlanRunner
{
    /// <summary>Calculates the settings.</summary>
    /// <param name="settings">The settings; they are copied, so they may change while it runs.</param>
    /// <param name="progress">Receives the progress after every run; may be <see langword="null"/>.</param>
    /// <param name="options">How to share the thread; the defaults of <see cref="RunnerOptions"/> when <see langword="null"/>.</param>
    /// <param name="cancellationToken">Stops the calculation at the next run.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidSettingsException">The settings have problems; no engine is called.</exception>
    /// <exception cref="OperationCanceledException">The calculation was cancelled.</exception>
    public static Task<PlanReport> RunAsync(
        PlanSettings settings,
        IProgress<RunProgress<PlanReport>>? progress = null,
        RunnerOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var run = new PlanRun();
        return ScenarioRunner.RunAsync(
            settings,
            run.Calculators,
            copy => copy.StartingCash,
            _ => Period.Month,
            PlanReport.Figures,
            run.Report,
            progress,
            options,
            cancellationToken,
            run.Record);
    }
}

/// <summary>
/// One calculation of a plan: the mapping of the settings' copy, and what the report keeps of every random run beyond
/// net worth: the month each milestone is reached in, and the run's total taxes.
/// </summary>
internal sealed class PlanRun
{
    private PlanMapping? _mapping;
    private Milestone[] _milestones = [];

    /// <summary>The month each milestone is reached in, per run; <see langword="null"/> when the run doesn't reach it.</summary>
    private int?[][] _reachedIn = [];

    private decimal[] _nominalTaxes = [];
    private decimal[] _realTaxes = [];

    /// <summary>Maps the copy and gives the plan's calculators.</summary>
    public EngineCalculators<PlanPeriodResult> Calculators(PlanSettings copy)
    {
        var mapping = copy.Map();
        var options = mapping.Options;
        var runs = copy.HasRanges() && copy.Scenarios.IncludeRandomRuns ? copy.Scenarios.Runs : 0;
        _mapping = mapping;
        _milestones = [.. options.Milestones];
        _reachedIn = [.. _milestones.Select(_ => new int?[runs])];
        _nominalTaxes = new decimal[runs];
        _realTaxes = new decimal[runs];
        return new EngineCalculators<PlanPeriodResult>(
            () => new PlanCalculator(options),
            scenario => new PlanCalculator(options, new ScenarioRateSelector(scenario)),
            () => new ScenarioPlanCalculator(options, copy.Scenarios.ToRandomSource(), copy.Scenarios.ToRandomOptions()));
    }

    /// <summary>Keeps what the report needs of one random run.</summary>
    public void Record(int run, IReadOnlyList<PlanPeriodResult> results)
    {
        var reachedIn = ReachedIn(results);
        for (var milestone = 0; milestone < _milestones.Length; milestone++)
        {
            _reachedIn[milestone][run] = reachedIn[milestone];
        }

        var taxes = TotalTaxes(results);
        _nominalTaxes[run] = taxes.Nominal;
        _realTaxes[run] = taxes.Real;
    }

    /// <summary>
    /// The report of the scenarios: of the random runs done so far, or of the average scenario without random runs (the one
    /// path with fixed rates).
    /// </summary>
    public PlanReport Report(PlanSettings copy, string snapshot, ScenarioReport<PlanPeriodResult> scenarios)
    {
        var mapping = _mapping ?? throw new InvalidOperationException("The plan is reported before it was mapped.");
        return new PlanReport
        {
            Settings = copy,
            Snapshot = snapshot,
            Mapping = mapping,
            Scenarios = scenarios,
            Milestones = scenarios.HasRandomRuns
                ? OutcomesOfRuns(copy, scenarios.Runs, scenarios.MeasuredBands)
                : OutcomesOfPath(copy, scenarios.Average, scenarios.MeasuredBands),
            TotalTaxes = scenarios.HasRandomRuns
                ? new AmountPercentiles(
                    PercentilesOf(_nominalTaxes, scenarios.Runs, scenarios.MeasuredBands),
                    PercentilesOf(_realTaxes, scenarios.Runs, scenarios.MeasuredBands))
                : AmountPercentiles.Single(TotalTaxes(scenarios.Average), scenarios.MeasuredBands),
        };
    }

    /// <summary>
    /// Each milestone's share of the first runs that reach it, and the percentiles of the month they do: over the runs that
    /// reach it, so fewer than all of them when some never do.
    /// </summary>
    private MilestoneOutcome[] OutcomesOfRuns(PlanSettings copy, int runs, IReadOnlyList<Band> bands) =>
    [
        .. copy.Milestones.Select((milestone, index) =>
        {
            var months = _reachedIn[index].Take(runs).OfType<int>().Select(month => (decimal)month).ToArray();
            return new MilestoneOutcome(
                milestone.Id,
                milestone.Name,
                runs > 0 ? months.Length / (decimal)runs : 0m,
                months.Length > 0 ? Percentiles.Of(new Distribution(months), bands) : null);
        }),
    ];

    /// <summary>Each milestone of one path: certain in its month when the path reaches it, and never otherwise.</summary>
    private MilestoneOutcome[] OutcomesOfPath(PlanSettings copy, IReadOnlyList<PlanPeriodResult> path, IReadOnlyList<Band> bands)
    {
        var reachedIn = ReachedIn(path);
        return
        [
            .. copy.Milestones.Select((milestone, index) => reachedIn[index] is { } month
                ? new MilestoneOutcome(milestone.Id, milestone.Name, 1m, Percentiles.Single(month, bands))
                : new MilestoneOutcome(milestone.Id, milestone.Name, 0m, null)),
        ];
    }

    /// <summary>The month each milestone is reached in, in the order of the milestones; <see langword="null"/> for never.</summary>
    private int?[] ReachedIn(IReadOnlyList<PlanPeriodResult> results)
    {
        var reachedIn = new int?[_milestones.Length];
        foreach (var result in results)
        {
            foreach (var milestone in result.Milestones)
            {
                var index = Array.IndexOf(_milestones, milestone);
                if (index >= 0)
                {
                    reachedIn[index] ??= result.PeriodNumber;
                }
            }
        }

        return reachedIn;
    }

    /// <summary>All taxes of a run added up, refunds counted, nominal and in money of the first year.</summary>
    private static Amount TotalTaxes(IReadOnlyList<PlanPeriodResult> results)
    {
        var nominal = 0m;
        var real = 0m;
        foreach (var result in results)
        {
            nominal += result.Taxes.Nominal;
            real += result.Taxes.Real;
        }

        return new Amount(nominal, real);
    }

    private static Percentiles PercentilesOf(decimal[] values, int runs, IReadOnlyList<Band> bands) =>
        Percentiles.Of(new Distribution(values.Take(runs)), bands);
}
