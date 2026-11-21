namespace InterestEngine.Plan;

/// <summary>
/// A moment of a plan that depends on how it goes, such as when the savings reach an amount or a home is bought: a
/// <see cref="Goal"/> or a <see cref="HomePurchase"/>. <see cref="Moment.At"/> lets a window start or stop when it is
/// reached.
/// </summary>
/// <remarks>
/// The milestones are checked at the start of every month, in the order of <see cref="PlanOptions.Milestones"/>, before
/// the money of the month moves: on what the pots hold at the end of the month before, after the milestones before them
/// that month. A milestone is reached in the first month, from <see cref="NotBefore"/> on, in which it is met, and it
/// stays reached. Each scenario and every random run reaches it in a month of its own, or never.
/// </remarks>
public abstract record Milestone
{
    private protected Milestone()
    {
    }

    /// <summary>The name of the milestone, unique in the plan, such as "Huis gekocht".</summary>
    public required string Name { get; init; }

    /// <summary>
    /// The first month the milestone can be reached in: <see cref="Moment.Start"/> unless set. It may be the moment another
    /// milestone is reached, as long as that one comes earlier in <see cref="PlanOptions.Milestones"/>; both can then be
    /// reached in the same month.
    /// </summary>
    public Moment NotBefore { get; init; } = Moment.Start;
}
