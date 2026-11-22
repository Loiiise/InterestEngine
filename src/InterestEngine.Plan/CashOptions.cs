using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Plan;

/// <summary>
/// The cash account of a plan (betaalrekening): every income comes in and every expense goes out here, and what the rules
/// don't move stays here.
/// </summary>
public sealed record CashOptions
{
    /// <summary>
    /// The interest per year on cash, fixed or a range, as an effective rate: 0 % unless set. It is charged on a balance
    /// below zero too.
    /// </summary>
    public Rate AnnualInterestRate { get; init; }

    /// <summary>
    /// What cash keeps before any <see cref="Save"/> takes something (buffer), in money of the first year: it follows
    /// <see cref="ReserveIndexation"/>. It doesn't hold back spending or repayments. It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal Reserve { get; init; }

    /// <summary>How <see cref="Reserve"/> changes from year to year. <see cref="Indexation.Inflation"/> unless set.</summary>
    public Indexation ReserveIndexation { get; init; } = Indexation.Inflation;

    /// <summary>
    /// What cash counts as when the plan is taxed: with an asset class it is one of the household's holdings in the taxes on
    /// capital of <see cref="PlanOptions.Taxation"/>, with what it holds on 1 January and its interest during the year.
    /// Moving money out of cash isn't a sale, so it pays no tax on realized gains. <see langword="null"/> (the default)
    /// leaves cash untaxed; an untaxed plan ignores it.
    /// </summary>
    public AssetClass? AssetClass { get; init; }
}
