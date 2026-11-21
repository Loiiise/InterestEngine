namespace InterestEngine.Plan;

/// <summary>
/// Where a <see cref="CashFlowItem"/> goes in real terms: it rises, or falls, by the same percentage above inflation at
/// each of the first <see cref="Years"/> yearly raises after the item starts, until it is exactly
/// <see cref="MonthlyAmount"/> in money of the first year, and after that it follows inflation alone.
/// </summary>
/// <remarks>
/// A net salary of 3,000 a month with a target of 4,500 in 10 years rises by about 4.1 % above inflation at the start of
/// each of the next 10 years, and then with inflation alone: a career that advances for a while and then levels off. The
/// raises come at the start of every year of the plan, so an item that starts during a year first grows at the start of
/// the next.
/// </remarks>
public sealed record RealTarget
{
    /// <summary>The amount every month the item reaches, in money of the first year. It must be positive.</summary>
    public required decimal MonthlyAmount { get; init; }

    /// <summary>The number of yearly raises it takes to get there. It must be at least 1.</summary>
    public required int Years { get; init; }
}
