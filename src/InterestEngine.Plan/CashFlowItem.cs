using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// One income or expense of a <see cref="CashFlow"/>: an amount in every month of its window, which changes from year to
/// year.
/// </summary>
/// <remarks>
/// The amount is in money of the first year of the plan, also when the item starts later. At the start of every year after
/// the first it follows <see cref="Indexation"/>; with a <see cref="RealTarget"/> it follows inflation in full and grows in
/// real terms besides. It applies in every month from <see cref="From"/> up to, not including, <see cref="Until"/>: an
/// item whose window is empty never applies.
/// </remarks>
public sealed record CashFlowItem
{
    /// <summary>What the item is, such as "Salaris" or "Huur".</summary>
    public required string Name { get; init; }

    /// <summary>The amount every month, in money of the first year. It must be 0 or more.</summary>
    public required decimal MonthlyAmount { get; init; }

    /// <summary>
    /// How the amount changes from year to year. <see cref="Indexation.Inflation"/> unless set. An item with a
    /// <see cref="RealTarget"/> follows inflation in full, so it leaves this as it is.
    /// </summary>
    public Indexation Indexation { get; init; } = Indexation.Inflation;

    /// <summary>
    /// The amount the item grows, or shrinks, to in real terms, and in how many years, such as a salary that rises for some
    /// years and then levels off. <see langword="null"/> (the default) lets it follow <see cref="Indexation"/> alone.
    /// </summary>
    public RealTarget? RealTarget { get; init; }

    /// <summary>The first month the item applies in: <see cref="Moment.Start"/> unless set.</summary>
    public Moment From { get; init; } = Moment.Start;

    /// <summary>
    /// The month the item stops applying in, so its last month is the one before: <see cref="Moment.Never"/> unless set.
    /// </summary>
    public Moment Until { get; init; } = Moment.Never;
}
