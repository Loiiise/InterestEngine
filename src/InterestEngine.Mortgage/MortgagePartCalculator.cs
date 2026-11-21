using System.Diagnostics;
using InterestEngine.Core;
using InterestEngine.Loan;

namespace InterestEngine.Mortgage;

/// <summary>
/// The engine of one loan part: the debt, the interest on it, and the payment at the end of every month.
/// </summary>
/// <remarks>
/// The <see cref="MortgageCalculator"/> passes in every month's rate and inflation, as fixed monthly rates in a
/// <see cref="PeriodInput"/>, so every part of a mortgage shares the rates the mortgage picked once.
/// </remarks>
internal sealed class MortgagePartCalculator : InterestEngineBase<LoanPeriodResult>
{
    public MortgagePartCalculator(MortgageRepaymentType repaymentType, int termInMonths)
        : base(new InterestEngineOptions { Period = Period.Month, InterestRate = default })
    {
        RepaymentType = repaymentType;
        TermInMonths = termInMonths;
    }

    /// <summary>How the part is paid off.</summary>
    public MortgageRepaymentType RepaymentType { get; }

    /// <summary>The term in months. Its last month, and every month after it, repays everything still owed.</summary>
    public int TermInMonths { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context)
    {
        // The debt and what it comes to with interest, worked out the way the engine calculates the month, so paying
        // everything owed leaves exactly nothing. Adjustments passed in for the end of the month don't count.
        var debt = context.OpeningBalance + context.PassedInAdjustment.AtStart;
        var owed = debt + debt * context.InterestRate;
        if (owed <= 0m)
        {
            return PeriodAdjustment.None;
        }

        var monthsLeft = TermInMonths - context.PeriodNumber + 1;
        var payment = monthsLeft <= 1
            ? owed
            : Math.Clamp(RegularPayment(debt, context.InterestRate, monthsLeft), 0m, owed);
        return new PeriodAdjustment(AtStart: 0m, AtEnd: -payment);
    }

    /// <inheritdoc />
    protected override LoanPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled)
    {
        // Paid at the end of the month, so deflated by the price index at the end of the month.
        var payment = -scheduled.AtEnd;
        var repayment = payment - result.Interest.Nominal;
        var paid = new Amount(payment, payment / result.PriceIndex);
        var repaid = new Amount(repayment, repayment / result.PriceIndex);

        var previous = (LoanPeriodResult?)context.Previous;
        return new LoanPeriodResult(result)
        {
            Payment = paid,
            Repayment = repaid,
            TotalPayments = Add(previous?.TotalPayments, paid),
            TotalRepayments = Add(previous?.TotalRepayments, repaid),
        };
    }

    /// <summary>The payment of a month before the last month of the term.</summary>
    /// <param name="debt">The debt before interest.</param>
    /// <param name="rate">The monthly rate.</param>
    /// <param name="monthsLeft">The months left in the term, counting this one; at least 2.</param>
    private decimal RegularPayment(decimal debt, decimal rate, int monthsLeft) => RepaymentType switch
    {
        MortgageRepaymentType.Annuity => Annuity(debt, rate, monthsLeft),
        MortgageRepaymentType.Linear => debt / monthsLeft + debt * rate,
        MortgageRepaymentType.InterestOnly => debt * rate,
        _ => throw new UnreachableException("The calculator accepts defined repayment types only."),
    };

    /// <summary>
    /// The equal payments that pay off a debt in the months left at a constant rate: B·r / (1 - (1 + r)^-m), or B / m
    /// at 0 %.
    /// </summary>
    private static decimal Annuity(decimal debt, decimal rate, int months)
    {
        if (rate == 0m)
        {
            return debt / months;
        }

        // Raising 1 / (1 + r) keeps the power at or below 1 for every rate above 0 %, so a high rate or a long term
        // can't overflow it.
        return debt * rate / (1m - Power(1m / (1m + rate), months));
    }

    /// <summary>Raises a value to a positive whole power by repeated squaring.</summary>
    private static decimal Power(decimal value, int exponent)
    {
        var result = 1m;
        for (var factor = value; exponent > 0; exponent >>= 1)
        {
            if ((exponent & 1) == 1)
            {
                result *= factor;
            }

            if (exponent > 1)
            {
                factor *= factor;
            }
        }

        return result;
    }

    private static Amount Add(Amount? total, Amount amount) =>
        total is { } sum ? new Amount(sum.Nominal + amount.Nominal, sum.Real + amount.Real) : amount;
}
