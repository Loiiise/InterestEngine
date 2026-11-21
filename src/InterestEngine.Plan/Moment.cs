namespace InterestEngine.Plan;

/// <summary>
/// The start of a month of a plan, when something starts or stops applying: <see cref="Start"/>, a month or a year of the
/// plan, or <see cref="Never"/>. A window from one moment until another includes the month of the first and stops before
/// the month of the second.
/// </summary>
/// <remarks>Two moments are equal when they are the start of the same month, or when both are <see cref="Never"/>.</remarks>
public abstract record Moment
{
    /// <summary>The last year whose first month is still an <see cref="int"/>.</summary>
    private const int LastYear = (int.MaxValue - 1) / 12 + 1;

    private protected Moment()
    {
    }

    /// <summary>The start of the plan: the start of its first month.</summary>
    public static Moment Start { get; } = new MonthMoment(1);

    /// <summary>
    /// A moment that never comes: a window that starts then never applies, and one that stops then never ends.
    /// </summary>
    public static Moment Never { get; } = new NeverMoment();

    /// <summary>The month of the plan this moment is the start of, or <see langword="null"/> when it never comes.</summary>
    internal abstract int? MonthNumber { get; }

    /// <summary>The start of a month of the plan.</summary>
    /// <param name="month">The month, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="month"/> is less than 1.</exception>
    public static Moment Month(int month)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        return new MonthMoment(month);
    }

    /// <summary>The start of a year of the plan: the start of its first month, 12 × (year - 1) + 1.</summary>
    /// <param name="year">The year, starting at 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="year"/> is less than 1, or so large that its first month is beyond the largest <see cref="int"/>.
    /// </exception>
    public static Moment Year(int year)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, LastYear);
        return new MonthMoment(12 * (year - 1) + 1);
    }

    /// <summary>
    /// Whether a month falls in the window from one moment until another: from the month of the first, up to but not
    /// including the month of the second.
    /// </summary>
    /// <param name="from">The first month of the window.</param>
    /// <param name="until">The month the window stops in.</param>
    /// <param name="month">The month, starting at 1.</param>
    internal static bool Contains(Moment from, Moment until, int month) =>
        from.MonthNumber is { } first && month >= first && (until.MonthNumber is not { } end || month < end);

    /// <summary>The start of a month of the plan.</summary>
    /// <param name="Number">The month, starting at 1.</param>
    private sealed record MonthMoment(int Number) : Moment
    {
        internal override int? MonthNumber => Number;
    }

    /// <summary>A moment that never comes.</summary>
    private sealed record NeverMoment : Moment
    {
        internal override int? MonthNumber => null;
    }
}
