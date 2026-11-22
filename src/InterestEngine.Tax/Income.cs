using InterestEngine.Core;

namespace InterestEngine.Tax;

/// <summary>
/// An income of the taxpayer over a range of calendar years, such as wages or a state pension. Incomes that apply in the
/// same year add up.
/// </summary>
public sealed record Income : IYearRange
{
    /// <inheritdoc />
    public int? FromYear { get; init; }

    /// <inheritdoc />
    public int? UntilYear { get; init; }

    /// <summary>
    /// The income per year, in money of the first year of the calculation, also when it starts later. It must be 0 or
    /// more.
    /// </summary>
    public required decimal Amount { get; init; }

    /// <summary>How the income changes from year to year. <see cref="Core.Indexation.Inflation"/> unless set.</summary>
    public Indexation Indexation { get; init; } = Indexation.Inflation;

    /// <summary>The currency of <see cref="Amount"/>. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
