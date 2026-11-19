using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

namespace InterestEngine.Pension;

/// <summary>
/// The outcome of one year of one route of a <see cref="PensionCalculator"/>: the pension pot or the alternative.
/// </summary>
/// <remarks>
/// The balances are what the pot holds, and <see cref="PeriodResult.Interest"/> is its return.
/// <see cref="PeriodResult.Adjustment"/> is <see cref="Contribution"/> minus <see cref="Payout"/>, plus the adjustments
/// passed in. The contribution is made at the start of the year, so it is deflated by the price index at the start of
/// the year; the payout is made at the end, so it is deflated by the price index at the end.
/// </remarks>
public sealed record PotPeriodResult : PeriodResult
{
    /// <summary>Creates the result of a year from its figures.</summary>
    /// <param name="figures">The figures of the year.</param>
    [SetsRequiredMembers]
    public PotPeriodResult(PeriodResult figures)
        : base(figures)
    {
    }

    /// <summary>
    /// The contribution at the start of the year (inleg): 0 after the accumulation years. Adjustments passed in are not
    /// part of it; they are part of <see cref="PeriodResult.Adjustment"/>.
    /// </summary>
    public Amount Contribution { get; init; }

    /// <summary>
    /// The payout at the end of the year (uitkering), as a positive amount: 0 during the accumulation years and once the
    /// pot is empty.
    /// </summary>
    public Amount Payout { get; init; }

    /// <summary>The sum of all contributions up to and including this year.</summary>
    public Amount TotalContributions { get; init; }

    /// <summary>The sum of all payouts up to and including this year.</summary>
    public Amount TotalPayouts { get; init; }
}
