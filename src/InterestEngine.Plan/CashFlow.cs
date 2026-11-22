using InterestEngine.Tax;

namespace InterestEngine.Plan;

/// <summary>
/// The money a household gets and spends every month: income, rent, living costs and other expenses. It all goes through
/// cash at the start of the month, before any <see cref="Save"/>, so what is spent is never saved or invested.
/// </summary>
public sealed record CashFlow
{
    /// <summary>
    /// The incomes, such as a net salary or a state pension; those that apply in a month add up. None unless set.
    /// </summary>
    public IReadOnlyList<CashFlowItem> Income { get; init; } = [];

    /// <summary>
    /// The rent (huur), paid in every month of its window in which the household owns no own home. None unless set.
    /// </summary>
    public CashFlowItem? Rent { get; init; }

    /// <summary>
    /// The cost of living (kosten van levensonderhoud), such as food, energy, insurance and transport, paid in every month
    /// of its window. None unless set.
    /// </summary>
    public CashFlowItem? LivingCosts { get; init; }

    /// <summary>
    /// Any other spending, such as childcare or a car; those that apply in a month add up. None unless set.
    /// </summary>
    public IReadOnlyList<CashFlowItem> OtherExpenses { get; init; } = [];

    /// <summary>
    /// Whether the net own income of <see cref="PlanOptions.Taxation"/> comes in too, every month as one more income: a
    /// twelfth of the year's incomes of <see cref="Taxation.Income"/>, minus the income tax on them alone; with a
    /// <see cref="PlanOptions.FiscalPartner"/>, the partner's net own income as well. It needs a taxation.
    /// <see langword="false"/> (the default) when <see cref="Income"/> holds the income after tax, and the incomes of
    /// the taxation only decide the rate at which the plan's items are taxed.
    /// </summary>
    public bool NetIncomeFromTaxation { get; init; }
}
