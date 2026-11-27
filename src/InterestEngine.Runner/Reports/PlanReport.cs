using InterestEngine.Plan;

namespace InterestEngine.Runner;

/// <summary>
/// What the plan page shows: net worth and its bands, each milestone's chance and timing, the taxes over the whole plan,
/// and the scenarios behind its charts and tables.
/// </summary>
public sealed class PlanReport
{
    /// <summary>The household's net worth at the end of a month.</summary>
    public static Figure<PlanPeriodResult> NetWorth { get; } = new("netWorth", result => result.ClosingBalance);

    /// <summary>Every figure the report records.</summary>
    public static IReadOnlyList<Figure<PlanPeriodResult>> Figures { get; } = [NetWorth];

    /// <summary>A copy of the settings it was calculated from.</summary>
    public PlanSettings Settings { get; internal init; } = null!;

    /// <summary>The settings it was calculated from, as JSON, to tell whether the results are out of date.</summary>
    public string Snapshot { get; internal init; } = "";

    /// <summary>The options it was calculated with, and the engine object of every account and milestone by id.</summary>
    public PlanMapping Mapping { get; internal init; } = null!;

    /// <summary>The scenarios, the example run and the bands.</summary>
    public ScenarioReport<PlanPeriodResult> Scenarios { get; internal init; } = null!;

    /// <summary>Every milestone's chance and timing, in the order of the milestones.</summary>
    public IReadOnlyList<MilestoneOutcome> Milestones { get; internal init; } = [];

    /// <summary>
    /// All taxes over the whole plan, refunds counted: the percentiles over the random runs of each run's total, or, all
    /// five, the average scenario's total without random runs (the one path's with fixed rates).
    /// </summary>
    public AmountPercentiles TotalTaxes { get; internal init; } = null!;

    /// <summary>Net worth at the end.</summary>
    public AmountPercentiles FinalNetWorth => Scenarios.AtEnd(NetWorth);

    /// <summary>
    /// The month a path reaches a milestone in, such as the minimum scenario's: for the range of a calculation without
    /// random runs. <see langword="null"/> when the path doesn't reach it.
    /// </summary>
    /// <param name="path">One of the paths of <see cref="Scenarios"/>.</param>
    /// <param name="milestoneId">The id of the milestone.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> or <paramref name="milestoneId"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException">The plan has no milestone with the id.</exception>
    public int? MonthReached(IReadOnlyList<PlanPeriodResult> path, string milestoneId)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(milestoneId);
        var milestone = Mapping.Milestones.TryGetValue(milestoneId, out var found)
            ? found
            : throw new KeyNotFoundException($"The plan has no milestone '{milestoneId}'.");
        return path.FirstOrDefault(result => result.Milestones.Contains(milestone))?.PeriodNumber;
    }
}

/// <summary>How likely a milestone is, and when it comes.</summary>
/// <param name="Id">The id of the milestone.</param>
/// <param name="Name">Its name.</param>
/// <param name="Share">
/// The share of the random runs that reach it, from 0 to 1. Without random runs, 1 when the average scenario reaches it
/// (the one path with fixed rates), else 0.
/// </param>
/// <param name="Month">
/// The percentiles of the plan month it is reached in, over the runs that reach it, or all five that path's month
/// without random runs; <see langword="null"/> when none does.
/// </param>
public sealed record MilestoneOutcome(string Id, string Name, decimal Share, Percentiles? Month);
