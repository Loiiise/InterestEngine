using InterestEngine.Core;

namespace InterestEngine.Loan;

/// <summary>
/// Calculates a loan period by period: the debt, the interest charged on it, and the payment at the end of every
/// period, with rates per year. It follows one scenario; use <see cref="ScenarioLoanCalculator"/> when a rate is a
/// range.
/// </summary>
/// <remarks>
/// <para>
/// The starting amount of a calculation is the amount borrowed, and the balances are the debt still owed: the
/// <see cref="PeriodResult.Interest"/> is the interest charged, and the <see cref="PeriodResult.Adjustment"/> is the
/// adjustments passed in minus the payment. A starting amount of zero or less owes nothing, so nothing is paid.
/// </para>
/// <para>
/// The loan pays at the end of every period, worked out again every period from the debt at its start, the adjustments
/// passed in for the start included, as <see cref="LoanOptions.RepaymentType"/> describes: an annuity pays the same while
/// its rate stays the same, a linear loan repays the same every period, an interest-only loan pays only interest, and a
/// fixed payment stays the same. The last period of the term, and any period after it, repays everything still owed. A
/// payment is never below zero and never more than is owed: when a rate below 0 % would make it negative, the loan pays
/// nothing and the negative interest lowers the debt. Once nothing is owed, nothing is paid.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>: an <see cref="AnnualRateSelector"/> picks each period's
/// annual value and converts it. With a variable rate an annuity's payment follows the rate and keeps the end of the
/// term, while a fixed payment keeps its amount, so the loan ends sooner or later. A fixed payment below the interest lets
/// the debt grow. The results report the rates per period.
/// </para>
/// <para>
/// The adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a <see cref="PeriodInput"/> are
/// made in full: a negative adjustment is an extra repayment, a positive one extra borrowing. The payments after it are
/// worked out from the new debt, so an annuity, linear or interest-only loan keeps the end of its term, and a fixed
/// payment ends sooner or later. An adjustment at the end of a period counts from the next period.
/// </para>
/// </remarks>
public sealed class LoanCalculator : InterestEngineBase<LoanPeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioLoanCalculator to calculate "
        + "all four.";

    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each period's annual value from a rate. Leave <see langword="null"/> to accept fixed rates only, or pass a
    /// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The period, the interest rate convention or the repayment type in <paramref name="options"/> is not a defined
    /// value, its term is less than 1, or its payment is zero or less.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A rate in <paramref name="options"/> is a range and no <paramref name="rateSelector"/> is given; an annuity,
    /// linear or interest-only loan has no term or has a payment; or a fixed-payment loan has no payment.
    /// </exception>
    public LoanCalculator(LoanOptions options, IRateSelector? rateSelector = null)
        : base(ToEngineOptions(options, rateSelector), new AnnualRateSelector(rateSelector, options.InterestRateConvention))
    {
        Options = options;
    }

    /// <summary>The configuration.</summary>
    public LoanOptions Options { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    protected override LoanPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled) =>
        throw new NotImplementedException();

    /// <summary>Checks the options and turns them into the options of the engine underneath.</summary>
    private static InterestEngineOptions ToEngineOptions(LoanOptions options, IRateSelector? rateSelector) =>
        throw new NotImplementedException();
}
