using InterestEngine.Core;

namespace InterestEngine.Pension;

/// <summary>
/// The configuration of a <see cref="PensionCalculator"/>: the return and the inflation both routes share, the years of
/// saving and of payouts, and the contribution. Every rate is per year, and so is every period.
/// </summary>
/// <remarks>
/// The capital both routes start with is the starting amount of a calculation. Taxes are not part of the configuration
/// yet: without them, the pension and the alternative grow and pay out alike.
/// </remarks>
public sealed record PensionOptions
{
    /// <summary>
    /// The return per year (rendement) on the pension pot and on the alternative alike, fixed or a range, as a
    /// fraction: <c>0.06m</c> for 6 %.
    /// </summary>
    public required Rate AnnualInterestRate { get; init; }

    /// <summary>The inflation per year, fixed or a range. <see langword="null"/> means 0 %.</summary>
    public Rate? AnnualInflationRate { get; init; }

    /// <summary>
    /// The number of years of saving before the pension date (opbouwfase), each of which starts with a contribution.
    /// 0 starts the payouts in the first year, so the starting amount is the pot at the pension date. It must not be
    /// negative.
    /// </summary>
    public required int AccumulationYears { get; init; }

    /// <summary>
    /// The number of years the pot pays out (uitkeringsduur), from the first year after the
    /// <see cref="AccumulationYears"/>. The last of them pays out everything left. It must be at least 1.
    /// </summary>
    public required int PayoutYears { get; init; }

    /// <summary>
    /// The gross amount deposited (inleg) at the start of the first accumulation year; later years follow
    /// <see cref="AnnualContributionIncrease"/> and <see cref="ContributionInflationLinkage"/>. 0 unless set. It must not
    /// be negative, as a pension pot can't be drawn on before the pension date.
    /// </summary>
    public decimal Contribution { get; init; }

    /// <summary>
    /// How much the contribution grows every year, as a fraction: <c>0.02m</c> raises it by 2 % every year after the
    /// first, compounding. It must be greater than -100 %; 0 keeps the contribution level. It multiplies with the rise
    /// from <see cref="ContributionInflationLinkage"/>, so with full linkage it is growth in real terms.
    /// </summary>
    public decimal AnnualContributionIncrease { get; init; }

    /// <summary>
    /// How strongly the contribution follows inflation (indexatie), from 0 to 1: every year after the first it rises by
    /// this share of the inflation of the year before, and falls by it after deflation. At 0 it ignores inflation; at 1
    /// it follows inflation in full and keeps its purchasing power; at 0.5 it rises by half the inflation. 0 unless set.
    /// The payouts don't follow it: they stay the annuity of what the pot holds.
    /// </summary>
    public decimal ContributionInflationLinkage { get; init; }
}
