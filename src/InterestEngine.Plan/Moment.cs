namespace InterestEngine.Plan;

/// <summary>
/// The start of a month of a plan, when something starts or stops applying: <see cref="Start"/>, a month or a year of the
/// plan, or <see cref="Never"/>. A window from one moment until another includes the month of the first and stops before
/// the month of the second.
/// </summary>
/// <remarks>Two moments are equal when they are the start of the same month, or when both are <see cref="Never"/>.</remarks>
public abstract record Moment
{
    private protected Moment()
    {
    }

    /// <summary>The start of the plan: the start of its first month.</summary>
    public static Moment Start { get; } = new MonthMoment(1);

    /// <summary>
    /// A moment that never comes: a window that starts then never applies, and one that stops then never ends.
    /// </summary>
    public static Moment Never { get; } = new NeverMoment();

    /// <summary>The start of a month of the plan.</summary>
    /// <param name="month">The month, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="month"/> is less than 1.</exception>
    public static Moment Month(int month) => new MonthMoment(month);

    /// <summary>The start of a year of the plan: the start of its first month, 12 × (year - 1) + 1.</summary>
    /// <param name="year">The year, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="year"/> is less than 1, or so large that its first month is beyond the largest <see cref="int"/>.
    /// </exception>
    public static Moment Year(int year) => new MonthMoment(12 * (year - 1) + 1);

    /// <summary>The start of a month of the plan.</summary>
    /// <param name="Number">The month, starting at 1.</param>
    private sealed record MonthMoment(int Number) : Moment;

    /// <summary>A moment that never comes.</summary>
    private sealed record NeverMoment : Moment;
}
