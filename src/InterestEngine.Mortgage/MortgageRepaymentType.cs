namespace InterestEngine.Mortgage;

/// <summary>How a loan part of a mortgage is paid off.</summary>
/// <remarks>
/// Every type pays at the end of every month, recalculated from the debt still owed, and repays everything still owed
/// in the last month of the term. Each part runs as a loan with the <see cref="InterestEngine.Loan.LoanRepaymentType"/>
/// of the same name; a loan's fixed payment has no counterpart here, as Dutch mortgages don't use it.
/// </remarks>
public enum MortgageRepaymentType
{
    /// <summary>
    /// An annuity mortgage (annuïteitenhypotheek): the same payment every month while the rate stays the same, of which
    /// a growing part pays off debt.
    /// </summary>
    Annuity,

    /// <summary>
    /// A linear mortgage (lineaire hypotheek): the same repayment every month, the amount borrowed divided by the term,
    /// plus the interest on the debt still owed, so the payment goes down every month.
    /// </summary>
    Linear,

    /// <summary>
    /// An interest-only mortgage (aflossingsvrije hypotheek): only the interest every month, and the whole debt in the
    /// last month of the term.
    /// </summary>
    InterestOnly,
}
