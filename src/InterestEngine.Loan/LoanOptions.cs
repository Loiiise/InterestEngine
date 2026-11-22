using InterestEngine.Core;

namespace InterestEngine.Loan;

/// <summary>
/// The configuration of a <see cref="LoanCalculator"/>: rates per year, how the loan is paid off, and its term.
/// </summary>
public sealed record LoanOptions
{
    /// <summary>
    /// The length of one period: how often interest is charged and a payment is made. Loans are usually paid monthly
    /// (<see cref="Period.Month"/>).
    /// </summary>
    public required Period Period { get; init; }

    /// <summary>
    /// The interest per year, fixed or a range for a variable rate, as <see cref="InterestRateConvention"/> describes.
    /// </summary>
    public required Rate AnnualInterestRate { get; init; }

    /// <summary>
    /// How <see cref="AnnualInterestRate"/> turns into a rate per period. <see cref="AnnualRateConvention.Effective"/>
    /// unless set, so the effective annual rate Dutch lenders must advertise (jaarlijks kostenpercentage) can be entered
    /// as it is; a borrowing rate quoted per month times twelve (debetrentevoet) goes with
    /// <see cref="AnnualRateConvention.Nominal"/>.
    /// </summary>
    public AnnualRateConvention InterestRateConvention { get; init; } = AnnualRateConvention.Effective;

    /// <summary>
    /// The inflation per year, fixed or a range, always as an effective rate. <see langword="null"/> means 0 %.
    /// </summary>
    public Rate? AnnualInflationRate { get; init; }

    /// <summary>How the loan is paid off. <see cref="LoanRepaymentType.Annuity"/> unless set.</summary>
    public LoanRepaymentType RepaymentType { get; init; } = LoanRepaymentType.Annuity;

    /// <summary>
    /// The term in periods (looptijd), counted from the first: 60 is five years of monthly payments. The last period of
    /// the term, and any period after it, repays everything still owed. Required for
    /// <see cref="LoanRepaymentType.Annuity"/>, <see cref="LoanRepaymentType.Linear"/> and
    /// <see cref="LoanRepaymentType.InterestOnly"/>, and optional for <see cref="LoanRepaymentType.FixedPayment"/>. At
    /// least 1 when set.
    /// </summary>
    public int? TermInPeriods { get; init; }

    /// <summary>
    /// The payment every period of a <see cref="LoanRepaymentType.FixedPayment"/> loan, and required for one: positive,
    /// and the same every period. The last payment is what is still owed. Leave it unset for the other repayment types,
    /// which work their payment out from the debt and the term.
    /// </summary>
    public decimal? Payment { get; init; }

    /// <summary>The currency of every amount the engine takes and returns. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
