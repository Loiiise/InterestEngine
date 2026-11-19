using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

namespace InterestEngine.Pension;

/// <summary>
/// The outcome of one year of a <see cref="PensionCalculator"/>: the pension pot, with the alternative next to it.
/// </summary>
/// <remarks>
/// <para>
/// The figures are those of the pension pot (lijfrente), as <see cref="PotPeriodResult"/> describes them: the balances
/// are what the pot holds, <see cref="PeriodResult.Interest"/> is its return, and <see cref="PeriodResult.Adjustment"/>
/// is <see cref="Contribution"/> minus <see cref="Payout"/>, plus the adjustments passed in.
/// </para>
/// <para>
/// <see cref="Alternative"/> is the same money invested outside a pension. Both routes share the return and the
/// inflation of the year, so their rates and price index are the same. Until taxes are calculated, so is everything
/// else.
/// </para>
/// </remarks>
public sealed record PensionPeriodResult : PeriodResult
{
    /// <summary>Creates the result of a year from the figures of the pension pot and the result of the alternative.</summary>
    /// <param name="figures">The figures of the pension pot in the year.</param>
    /// <param name="alternative">The result of the alternative in the year.</param>
    [SetsRequiredMembers]
    public PensionPeriodResult(PeriodResult figures, PotPeriodResult alternative)
        : base(figures)
    {
        Alternative = alternative;
    }

    /// <summary>The contribution to the pension pot at the start of the year (inleg): 0 after the accumulation years.</summary>
    public Amount Contribution { get; init; }

    /// <summary>
    /// The payout of the pension pot at the end of the year (lijfrente-uitkering), as a positive amount: 0 during the
    /// accumulation years and once the pot is empty.
    /// </summary>
    public Amount Payout { get; init; }

    /// <summary>The sum of all contributions to the pension pot up to and including this year.</summary>
    public Amount TotalContributions { get; init; }

    /// <summary>The sum of all payouts of the pension pot up to and including this year.</summary>
    public Amount TotalPayouts { get; init; }

    /// <summary>The result of the alternative: the same money, invested outside a pension.</summary>
    public PotPeriodResult Alternative { get; init; }
}
