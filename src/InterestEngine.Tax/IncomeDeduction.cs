namespace InterestEngine.Tax;

/// <summary>
/// A deduction from the own income before the income tax that follows from the income itself, and so is the same for
/// everyone with that income, such as a fixed allowance for the costs of work (Werbungskosten-Pauschbetrag) or a share of
/// the salary (the French 10 %): <see cref="Amount"/> plus <see cref="Brackets"/> on the own income, never more than the
/// own income.
/// </summary>
/// <remarks>
/// It isn't meant for what someone spends, such as gifts, as that depends on more than the income. The amounts are in money
/// of the first year of a calculation and follow <see cref="TaxSystem.AmountsIndexation"/>; the rates stay as they are.
/// </remarks>
public sealed record IncomeDeduction
{
    /// <summary>A fixed amount, in money of the first year. It must be 0 or more; 0 unless set.</summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// How the deduction changes per euro of own income: a positive rate builds it up and a negative one phases it out, so
    /// 10 % up to €14,000 is <c>[new(0m, 0.10m), new(140_000m, 0m)]</c>. <see cref="Tax.Brackets.Empty"/> (the default)
    /// keeps it at <see cref="Amount"/>.
    /// </summary>
    public Brackets Brackets { get; init; } = Brackets.Empty;

    /// <summary>
    /// The deduction from an own income: <see cref="Amount"/> plus <see cref="Brackets"/> applied to the income, both
    /// indexed, from 0 up to the own income.
    /// </summary>
    /// <param name="ownIncome">The own income, in money of the year.</param>
    /// <param name="index">How much the tax amounts have grown since the first year of the calculation; 1 in the first.</param>
    public decimal Calculate(decimal ownIncome, decimal index = 1m) =>
        Math.Clamp(Amount * index + Brackets.Apply(ownIncome, index), 0m, Math.Max(0m, ownIncome));
}
