namespace InterestEngine.Plan;

/// <summary>
/// A rule that moves money from cash into an account in every month of its window: a <see cref="Save"/> or a
/// <see cref="Repay"/>.
/// </summary>
public abstract record AllocationRule
{
    private protected AllocationRule()
    {
    }

    /// <summary>The first month the rule applies in: <see cref="Moment.Start"/> unless set.</summary>
    public Moment From { get; init; } = Moment.Start;

    /// <summary>
    /// The month the rule stops applying in, so its last month is the one before: <see cref="Moment.Never"/> unless set.
    /// </summary>
    public Moment Until { get; init; } = Moment.Never;
}
