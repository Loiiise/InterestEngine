using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// Contributes to a pension at the start of every year of the plan in its window that is one of the pension's
/// accumulation years: a yearly amount, from what cash holds above its reserve and, for what cash can't give, from the
/// <see cref="PaidFrom"/> pots. It is optional, like a <see cref="Save"/>, and takes its turn among them.
/// </summary>
/// <remarks>
/// The rule contributes in the first month of a year only, so a window that starts during a year first contributes at the
/// start of the next. Several rules for one pension add up.
/// </remarks>
public sealed record ContributeToPension : AllocationRule
{
    /// <summary>The pension to contribute to. It must be one of the plan's accounts.</summary>
    public required PensionAccount Account { get; init; }

    /// <summary>
    /// The contribution every year, in money of the first year: it follows <see cref="AmountIndexation"/>. It must be 0 or
    /// more.
    /// </summary>
    public required decimal YearlyAmount { get; init; }

    /// <summary>
    /// How <see cref="YearlyAmount"/> changes from year to year. <see cref="Indexation.Inflation"/> unless set.
    /// </summary>
    public Indexation AmountIndexation { get; init; } = Indexation.Inflation;

    /// <summary>
    /// The pots that give what cash can't, in order, each as far as it holds it, such as savings put aside for the
    /// contribution: every pot one of the plan's accounts, and named once. None unless set.
    /// </summary>
    public IReadOnlyList<PotAccount> PaidFrom { get; init; } = [];
}
