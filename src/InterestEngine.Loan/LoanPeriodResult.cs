using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

namespace InterestEngine.Loan;

/// <summary>The outcome of one period of a <see cref="LoanCalculator"/>.</summary>
/// <remarks>
/// The balances are the debt still owed, <see cref="PeriodResult.Interest"/> is the interest charged, and
/// <see cref="PeriodResult.InterestRate"/> is the rate per period. The payment is made at the end of the period:
/// <see cref="PeriodResult.Adjustment"/> is the adjustments passed in minus <see cref="Payment"/>, and the payment and the
/// repayment are deflated by the price index at the end of the period.
/// </remarks>
public sealed record LoanPeriodResult : PeriodResult
{
    /// <summary>Creates the result of a period from its figures.</summary>
    /// <param name="figures">The figures of the period.</param>
    [SetsRequiredMembers]
    public LoanPeriodResult(PeriodResult figures)
        : base(figures)
    {
    }

    /// <summary>
    /// The payment at the end of the period (bruto maandlast for a monthly loan): the interest plus
    /// <see cref="Repayment"/>. It is 0 once nothing is owed.
    /// </summary>
    public Amount Payment { get; init; }

    /// <summary>
    /// The part of <see cref="Payment"/> that pays off debt (aflossing): the payment minus the interest. It is below zero
    /// when a fixed payment doesn't cover the interest, so the debt grows. Extra repayments passed in are not part of it;
    /// they are part of <see cref="PeriodResult.Adjustment"/>.
    /// </summary>
    public Amount Repayment { get; init; }

    /// <summary>The sum of all payments up to and including this period.</summary>
    public Amount TotalPayments { get; init; }

    /// <summary>The sum of all repayments up to and including this period.</summary>
    public Amount TotalRepayments { get; init; }
}
