namespace InterestEngine.Loan;

/// <summary>How a <see cref="LoanCalculator"/> pays off its loan.</summary>
/// <remarks>
/// Every type pays at the end of every period, worked out again every period from the debt still owed. The last period
/// of the term, and any period after it, repays everything still owed. A payment is never below zero and never more
/// than is owed.
/// </remarks>
public enum LoanRepaymentType
{
    /// <summary>
    /// An annuity loan (annuïteitenlening): the same payment every period while the rate stays the same, of which a
    /// growing part pays off debt. The payment pays off the debt in the periods left, so a change of rate changes the
    /// payment and keeps the end of the term.
    /// </summary>
    Annuity,

    /// <summary>
    /// A linear loan (lineaire lening): the same repayment every period, the debt divided by the periods left, plus the
    /// interest on the debt still owed, so the payment goes down every period.
    /// </summary>
    Linear,

    /// <summary>
    /// An interest-only loan (aflossingsvrije lening): only the interest every period, and the whole debt in the last
    /// period of the term.
    /// </summary>
    InterestOnly,

    /// <summary>
    /// A fixed payment every period, <see cref="LoanOptions.Payment"/>, until the debt is paid off, as with a revolving
    /// credit (doorlopend krediet). A change of rate changes how long that takes. With a term, the last period of the
    /// term pays everything still owed, a balloon payment (slottermijn); without one, the loan runs until it is paid off.
    /// </summary>
    FixedPayment,
}
