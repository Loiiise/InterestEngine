using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

namespace InterestEngine.Mortgage;

/// <summary>The outcome of one month of one loan part of a <see cref="MortgageCalculator"/>.</summary>
/// <remarks>
/// The balances are the debt still owed, and <see cref="PeriodResult.InterestRate"/> is the monthly rate the part paid.
/// The payment is made at the end of the month: <see cref="PeriodResult.Adjustment"/> is the adjustments passed in
/// minus <see cref="Payment"/>, and the payment is deflated by the price index at the end of the month.
/// </remarks>
public sealed record MortgagePartPeriodResult : PeriodResult
{
    /// <summary>Creates the result of a month from its figures.</summary>
    /// <param name="figures">The figures of the month.</param>
    [SetsRequiredMembers]
    public MortgagePartPeriodResult(PeriodResult figures)
        : base(figures)
    {
    }

    /// <summary>
    /// The payment at the end of the month (bruto maandlast): the interest plus <see cref="Repayment"/>. It is 0 once
    /// nothing is owed.
    /// </summary>
    public Amount Payment { get; init; }

    /// <summary>
    /// The part of <see cref="Payment"/> that pays off debt (aflossing): the payment minus the interest. Extra
    /// repayments passed in are not part of it; they are part of <see cref="PeriodResult.Adjustment"/>.
    /// </summary>
    public Amount Repayment { get; init; }

    /// <summary>The sum of all payments up to and including this month.</summary>
    public Amount TotalPayments { get; init; }

    /// <summary>The sum of all repayments up to and including this month.</summary>
    public Amount TotalRepayments { get; init; }
}
