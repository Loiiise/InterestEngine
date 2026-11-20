namespace InterestEngine.Tax;

/// <summary>
/// An amount subtracted from the income tax (heffingskorting): <see cref="Amount"/>, changed by
/// <see cref="Brackets"/> as the income rises, and never below 0.
/// </summary>
/// <remarks>
/// The Dutch algemene heffingskorting is an amount that phases out from an income on: a bracket with a negative rate.
/// The arbeidskorting builds up from 0 with positive rates and phases out with a negative one. All credits together never
/// take the tax below 0.
/// </remarks>
public sealed record TaxCredit
{
    /// <summary>
    /// The income the credit builds up and phases out with. <see cref="TaxCreditBasis.TaxableIncome"/> unless set.
    /// </summary>
    public TaxCreditBasis Basis { get; init; } = TaxCreditBasis.TaxableIncome;

    /// <summary>The credit at an income of 0, in money of the first year. It must be 0 or more.</summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// How the credit changes per euro of income: a positive rate builds it up and a negative one phases it out.
    /// <see cref="Tax.Brackets.Empty"/> (the default) keeps it at <see cref="Amount"/>.
    /// </summary>
    public Brackets Brackets { get; init; } = Brackets.Empty;

    /// <summary>
    /// The credit at an income: <see cref="Amount"/> plus <see cref="Brackets"/> applied to the income, both indexed, and
    /// never below 0.
    /// </summary>
    /// <param name="income">The income of <see cref="Basis"/>, in money of the moment.</param>
    /// <param name="index">How much the tax amounts have grown since the first year of the calculation; 1 in the first.</param>
    public decimal Calculate(decimal income, decimal index = 1m) =>
        Math.Max(0m, Amount * index + Brackets.Apply(income, index));
}
