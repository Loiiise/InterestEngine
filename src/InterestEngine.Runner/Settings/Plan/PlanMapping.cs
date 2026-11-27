using InterestEngine.Plan;

namespace InterestEngine.Runner;

/// <summary>
/// The engine's options of a plan, with the engine object of every account and milestone by its id: what a page needs to
/// find an account's figures in the results (<see cref="PlanPeriodResult.Accounts"/>, <see cref="PlanPeriodResult.Of{TResult}"/>)
/// or a milestone in <see cref="PlanPeriodResult.Milestones"/>.
/// </summary>
public sealed class PlanMapping
{
    /// <summary>The engine's options.</summary>
    public PlanOptions Options { get; internal init; } = null!;

    /// <summary>The engine object of every account, by id; a debt's is the pot below zero.</summary>
    public IReadOnlyDictionary<string, PlanAccount> Accounts { get; internal init; } = new Dictionary<string, PlanAccount>();

    /// <summary>The engine object of every milestone, by id.</summary>
    public IReadOnlyDictionary<string, Milestone> Milestones { get; internal init; } = new Dictionary<string, Milestone>();
}
