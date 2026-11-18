using InterestEngine.Core;

namespace InterestEngine.CompoundInterest;

/// <summary>
/// The configuration of a <see cref="CompoundInterestCalculator"/>: rates per year and a contribution per period.
/// </summary>
public sealed record CompoundInterestOptions
{
    /// <summary>
    /// The length of one period: how often interest is credited and the contribution is made. With an effective
    /// interest rate a <see cref="Period.Month"/> calculation grows as much per year as a <see cref="Period.Year"/>
    /// one; it shows every month and takes monthly contributions.
    /// </summary>
    public required Period Period { get; init; }

    /// <summary>
    /// The interest or return per year, fixed or a range, as <see cref="InterestRateConvention"/> describes.
    /// </summary>
    public required Rate AnnualInterestRate { get; init; }

    /// <summary>
    /// How <see cref="AnnualInterestRate"/> turns into a rate per period. <see cref="AnnualRateConvention.Effective"/>
    /// unless set, as savings rates and investment returns are usually quoted.
    /// </summary>
    public AnnualRateConvention InterestRateConvention { get; init; } = AnnualRateConvention.Effective;

    /// <summary>
    /// The inflation per year, fixed or a range, always as an effective rate. <see langword="null"/> means 0 %.
    /// </summary>
    public Rate? AnnualInflationRate { get; init; }

    /// <summary>
    /// The amount deposited (positive) or withdrawn (negative) every period of the first year; later years follow
    /// <see cref="AnnualContributionIncrease"/>. A withdrawal never takes more than the balance holds.
    /// </summary>
    public decimal Contribution { get; init; }

    /// <summary>When in each period the contribution is made. <see cref="ContributionTiming.Start"/> unless set.</summary>
    public ContributionTiming ContributionTiming { get; init; } = ContributionTiming.Start;

    /// <summary>
    /// How much the contribution grows every year, as a fraction: <c>0.02m</c> raises it by 2 % at the start of every
    /// year after the first, compounding. It must be greater than -100 %; 0 keeps the contribution level.
    /// </summary>
    public decimal AnnualContributionIncrease { get; init; }
}
