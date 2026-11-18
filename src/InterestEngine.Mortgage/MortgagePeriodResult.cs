using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

namespace InterestEngine.Mortgage;

/// <summary>The outcome of one month of a <see cref="MortgageCalculator"/>: all its loan parts together.</summary>
/// <remarks>
/// <para>
/// Every amount is the sum of that amount over the <see cref="Parts"/>, nominal and real alike. The balances are the
/// debt still owed, <see cref="PeriodResult.Interest"/> is the interest charged, and
/// <see cref="PeriodResult.Adjustment"/> is the adjustments passed in minus <see cref="Payment"/>.
/// </para>
/// <para>
/// <see cref="PeriodResult.InterestRate"/> is the average of the monthly rates of the parts, weighted by the debt each
/// had before interest; once nothing is owed, it is the rate of the main part. Every part shares the inflation, so the
/// inflation and the price index are those of every part.
/// </para>
/// </remarks>
public sealed record MortgagePeriodResult : PeriodResult
{
    /// <summary>Creates the result of a month from its figures and the results of its loan parts.</summary>
    /// <param name="figures">The figures of the month.</param>
    /// <param name="parts">The results of the loan parts in the month, the main part first.</param>
    [SetsRequiredMembers]
    public MortgagePeriodResult(PeriodResult figures, MortgagePartResults parts)
        : base(figures)
    {
        Parts = parts;
    }

    /// <summary>The payments at the end of the month (bruto maandlast) of all parts together.</summary>
    public Amount Payment { get; init; }

    /// <summary>The part of <see cref="Payment"/> that pays off debt (aflossing).</summary>
    public Amount Repayment { get; init; }

    /// <summary>The sum of all payments up to and including this month.</summary>
    public Amount TotalPayments { get; init; }

    /// <summary>The sum of all repayments up to and including this month.</summary>
    public Amount TotalRepayments { get; init; }

    /// <summary>The result of every loan part: the main part first, then the additional parts in their order.</summary>
    public MortgagePartResults Parts { get; init; }
}
