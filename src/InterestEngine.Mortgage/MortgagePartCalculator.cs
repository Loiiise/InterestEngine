using InterestEngine.Core;

namespace InterestEngine.Mortgage;

/// <summary>
/// The engine of one loan part: the debt, the interest on it, and the payment at the end of every month.
/// </summary>
/// <remarks>
/// The <see cref="MortgageCalculator"/> passes in every month's rate and inflation, as fixed monthly rates in a
/// <see cref="PeriodInput"/>, so every part of a mortgage shares the rates the mortgage picked once.
/// </remarks>
internal sealed class MortgagePartCalculator : InterestEngineBase<MortgagePartPeriodResult>
{
    public MortgagePartCalculator(RepaymentType repaymentType, int termInMonths)
        : base(new InterestEngineOptions { Period = Period.Month, InterestRate = default })
    {
        RepaymentType = repaymentType;
        TermInMonths = termInMonths;
    }

    /// <summary>How the part is paid off.</summary>
    public RepaymentType RepaymentType { get; }

    /// <summary>The term in months. Its last month, and every month after it, repays everything still owed.</summary>
    public int TermInMonths { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    protected override MortgagePartPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled) =>
        throw new NotImplementedException();
}
