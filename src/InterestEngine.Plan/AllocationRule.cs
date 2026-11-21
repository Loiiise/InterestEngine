namespace InterestEngine.Plan;

/// <summary>
/// A rule that moves money from cash into an account in its window: a <see cref="Save"/>, a <see cref="Repay"/> or a
/// <see cref="ContributeToPension"/>.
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
