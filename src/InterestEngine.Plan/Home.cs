using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// A home of a plan, owned from the start (<see cref="PlanOptions.Homes"/>) or bought at a <see cref="HomePurchase"/>,
/// with the mortgages that finance it.
/// </summary>
/// <remarks>
/// A home counts towards net worth at its value, which follows <see cref="ValueIndexation"/> at the start of every year
/// after the first; the change in its value counts as return. While the home is owned it costs
/// <see cref="YearlyCostShare"/> of its value a year, paid monthly. An own home, the one the household lives in, stops the
/// rent; a plan can have one at most, as homes can't be sold yet. In a taxed plan the own home counts in the income tax,
/// with its imputed rent and the deductible interest of its mortgages; another home pays the taxes on real estate.
/// </remarks>
public sealed record Home
{
    /// <summary>The name of the home, unique in the plan, such as "Appartement".</summary>
    public required string Name { get; init; }

    /// <summary>
    /// The value of the home in money of the first year: the price, for a home that is bought. It must be 0 or more.
    /// </summary>
    public required decimal Value { get; init; }

    /// <summary>How <see cref="Value"/> changes from year to year. <see cref="Indexation.Inflation"/> unless set.</summary>
    public Indexation ValueIndexation { get; init; } = Indexation.Inflation;

    /// <summary>
    /// Whether the household lives in the home (eigen woning), so it pays no rent while owning it. <see langword="true"/>
    /// unless set.
    /// </summary>
    public bool IsOwnHome { get; init; } = true;

    /// <summary>
    /// What owning the home costs every year, such as maintenance, insurance and property tax (onderhoud,
    /// opstalverzekering, OZB), as a part of its value; it is paid monthly. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal YearlyCostShare { get; init; }

    /// <summary>The mortgages that finance the home, each a mortgage of this home only. None unless set.</summary>
    public IReadOnlyList<MortgageAccount> Mortgages { get; init; } = [];
}
