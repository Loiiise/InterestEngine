using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Pension;

/// <summary>
/// The configuration of a <see cref="PensionCalculator"/>: the return and the inflation both routes share, the years of
/// saving and of payouts, the contribution, and how the owner is taxed. Every rate is per year, and so is every period.
/// </summary>
/// <remarks>
/// The capital both routes start with is the starting amount of a calculation. Without a <see cref="Taxation"/>, the
/// pension and the alternative grow and pay out alike.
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

    /// <summary>
    /// How the owner is taxed: the income tax of <see cref="Taxation.System"/> on the contributions and the payouts of the
    /// pension, and its capital taxes on the alternative, against the owner's own income, each in the calendar years it
    /// applies in. <see langword="null"/> (the default) leaves both routes untaxed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every accumulation year, the contribution up to <see cref="TaxSystem.PensionDeductionLimit"/> is deducted from the
    /// income, and what that saves in income tax is refunded. The pension pot takes the whole contribution and the
    /// alternative the contribution minus the refund, so both routes cost the same.
    /// </para>
    /// <para>
    /// Every payout of the pension is taxed as income, on top of the own income of its year, except the part that pays
    /// back contributions that were not deducted (saldomethode); the starting amount counts as deducted. The pension pot
    /// pays no capital tax. The alternative pays the capital taxes of <see cref="AlternativeAssetClass"/>: a tax on what
    /// it holds from the pot at the end of every year, before its payout, and a tax on realized gains out of its payouts.
    /// </para>
    /// <para>
    /// Left out: the adjustments passed in are neither deducted nor taxed in the pension, and don't count as
    /// contributions that come back tax-free. In the alternative, though, a deposit adds to its cost, and a withdrawal
    /// can realize a gain whose tax comes off its net payout. Taking money out of the pension early isn't taxed, as
    /// cashing it in would be. The yearly cap on the contributions that come back tax-free isn't applied, and a
    /// contribution deducted in a year without an income tax still counts as deducted.
    /// </para>
    /// </remarks>
    public Taxation? Taxation { get; init; }

    /// <summary>
    /// What the alternative holds, which decides the capital taxes of <see cref="Taxation"/> it pays.
    /// <see cref="AssetClass.Investments"/> unless set.
    /// </summary>
    public AssetClass AlternativeAssetClass { get; init; } = AssetClass.Investments;

    /// <summary>The currency of every amount the engine takes and returns. <see cref="Currency.EUR"/> unless set.</summary>
    public Currency Currency { get; init; } = Currency.EUR;
}
