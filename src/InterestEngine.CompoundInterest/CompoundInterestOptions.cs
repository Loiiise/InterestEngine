using InterestEngine.Core;
using InterestEngine.Tax;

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
    /// <see cref="AnnualContributionIncrease"/> and <see cref="ContributionInflationLinkage"/>. A withdrawal never takes
    /// more than the balance holds.
    /// </summary>
    public decimal Contribution { get; init; }

    /// <summary>When in each period the contribution is made. <see cref="ContributionTiming.Start"/> unless set.</summary>
    public ContributionTiming ContributionTiming { get; init; } = ContributionTiming.Start;

    /// <summary>
    /// How much the contribution grows every year, as a fraction: <c>0.02m</c> raises it by 2 % at the start of every
    /// year after the first, compounding. It must be greater than -100 %; 0 keeps the contribution level. It multiplies
    /// with the rise from <see cref="ContributionInflationLinkage"/>, so with full linkage it is growth in real terms.
    /// </summary>
    public decimal AnnualContributionIncrease { get; init; }

    /// <summary>
    /// How strongly the contribution follows inflation, from 0 to 1: at the start of every year after the first it rises
    /// by this share of the inflation of the year before, and falls by it after deflation. At 0 it ignores inflation; at
    /// 1 it follows inflation in full, so a contribution due at the start of a year keeps its purchasing power; at 0.5 it
    /// rises by half the inflation. 0 unless set. A withdrawal follows inflation the same way.
    /// </summary>
    public decimal ContributionInflationLinkage { get; init; }

    /// <summary>
    /// How the pot is taxed: the capital taxes of <see cref="Taxation.System"/> for <see cref="AssetClass"/>, each in the
    /// calendar years it applies in. <see langword="null"/> (the default) leaves the pot untaxed.
    /// </summary>
    /// <remarks>
    /// Every tax is settled at the end of the last period of each tax year. A tax on what the pot holds (on
    /// <see cref="CapitalTaxBase.Wealth"/>, a <see cref="CapitalTaxBase.DeemedReturn"/> or the
    /// <see cref="CapitalTaxBase.ActualReturn"/>) is paid from the pot, before the withdrawal of that moment, which then
    /// takes at most what is left. A tax on <see cref="CapitalTaxBase.RealizedGain"/> is paid out of the year's
    /// withdrawals, so the pot itself isn't touched. The allowances and losses are this pot's alone: they aren't shared
    /// with pots in other calculations, and debts don't lower the tax.
    /// </remarks>
    public Taxation? Taxation { get; init; }

    /// <summary>
    /// What the pot holds, which decides the capital taxes of <see cref="Taxation"/> that apply: required when the pot
    /// is taxed, and ignored when it isn't.
    /// </summary>
    public AssetClass? AssetClass { get; init; }

    /// <summary>The currency of every amount the engine takes and returns. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
