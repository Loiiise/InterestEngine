using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>A milestone reached once some pots hold an amount together, such as savings for a home.</summary>
public sealed record Goal : Milestone
{
    /// <summary>The pots whose balances count: each one of the plan's accounts, and named once.</summary>
    public required IReadOnlyList<PotAccount> Accounts { get; init; }

    /// <summary>
    /// The amount the pots must hold together, in money of the first year: it follows <see cref="AmountIndexation"/>. It
    /// must be 0 or more.
    /// </summary>
    public required decimal Amount { get; init; }

    /// <summary>How <see cref="Amount"/> changes from year to year. <see cref="Indexation.Inflation"/> unless set.</summary>
    public Indexation AmountIndexation { get; init; } = Indexation.Inflation;
}
