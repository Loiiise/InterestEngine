using InterestEngine.Mortgage;

namespace InterestEngine.Plan;

/// <summary>
/// A mortgage of a plan, run on a <see cref="MortgageCalculator"/>. It belongs to one <see cref="Home"/> and starts when
/// that home is the plan's: in the first month for a home owned from the start, in the month of the purchase for a home
/// bought.
/// </summary>
/// <remarks>
/// <para>
/// The mortgage keeps its own schedule: it pays at the end of every month, and the plan pays that from cash like the
/// spending, before any <see cref="Save"/>; what cash can't pay the <see cref="PlanOptions.Withdrawals"/> refill. Its
/// term, fixed-rate periods and deduction months count from its own first month. It shares the plan's inflation, and its
/// follow-up rate, fixed or a range, is placed at the plan's position like every rate.
/// </para>
/// <para>
/// In the plan a mortgage is a debt: its balances count below zero, its payments are deposits that pay it off, what it
/// borrows is a withdrawal, and its interest counts against the return. In a taxed plan a mortgage of the own home counts
/// in the income tax, and one of a home that isn't the own home is a debt in the household's taxes on capital.
/// </para>
/// </remarks>
public sealed record MortgageAccount : PlanAccount<MortgagePeriodResult>
{
    /// <summary>
    /// The mortgage's settings: its loan parts, rates and terms. It must leave its inflation, taxation and home value
    /// unset, as the plan's inflation and taxation and the value of its home count; so its engine's results report no
    /// home value, and an equity of minus the debt. In a taxed plan the interest within its deduction months is deducted
    /// from the income when its home is the own home.
    /// </summary>
    public required MortgageOptions Options { get; init; }

    /// <summary>
    /// What the mortgage borrows. For a home owned from the start it is the debt still owed then, and must be set. For a
    /// home that is bought it is an amount in money of the first year, which follows the value of the home; exactly one
    /// mortgage of a purchase leaves it unset and borrows the rest of the price. It must be positive when set.
    /// </summary>
    public decimal? Principal { get; init; }
}
