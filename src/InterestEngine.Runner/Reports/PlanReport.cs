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
    /// All taxes over the whole plan, refunds counted: the percentiles over the random runs of each run's total, or the one
    /// path's total with fixed rates.
    /// </summary>
    public AmountPercentiles TotalTaxes { get; internal init; } = null!;

    /// <summary>Net worth at the end.</summary>
    public AmountPercentiles FinalNetWorth => throw new NotImplementedException();
}

/// <summary>How likely a milestone is, and when it comes.</summary>
/// <param name="Id">The id of the milestone.</param>
/// <param name="Name">Its name.</param>
/// <param name="Share">
/// The share of the random runs that reach it, from 0 to 1; with fixed rates 1 when the one path reaches it, else 0.
/// </param>
/// <param name="Month">
/// The percentiles of the plan month it is reached in, over the runs that reach it; <see langword="null"/> when none
/// does.
/// </param>
public sealed record MilestoneOutcome(string Id, string Name, decimal Share, Percentiles? Month);
