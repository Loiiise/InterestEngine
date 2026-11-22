using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;
using InterestEngine.Tax;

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
/// inflation of the year, so their rates and price index are the same. Without a taxation, so is everything else, and
/// every tax figure is 0. With one, the alternative takes <see cref="NetContribution"/> and pays its capital taxes, while
/// the payouts of the pension are taxed as income.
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

    /// <summary>
    /// The part of <see cref="Contribution"/> deducted from the income: at most <see cref="TaxSystem.PensionDeductionLimit"/>.
    /// Deflated at the start of the year.
    /// </summary>
    public Amount DeductedContribution { get; init; }

    /// <summary>
    /// What deducting <see cref="DeductedContribution"/> saves in income tax in the year (teruggave), counted at the start
    /// of the year with the contribution.
    /// </summary>
    public Amount TaxRefund { get; init; }

    /// <summary>
    /// What the contribution costs after the refund (netto inleg): <see cref="Contribution"/> minus
    /// <see cref="TaxRefund"/>. The alternative takes it as its contribution.
    /// </summary>
    public Amount NetContribution { get; init; }

    /// <summary>
    /// The income tax on <see cref="Payout"/>, on top of the own income of the year, after the contributions that were
    /// not deducted have come back tax-free. Deflated at the end of the year.
    /// </summary>
    public Amount PayoutTax { get; init; }

    /// <summary>The payout after its tax (netto uitkering): <see cref="Payout"/> minus <see cref="PayoutTax"/>.</summary>
    public Amount NetPayout { get; init; }

    /// <summary>The sum of all tax refunds up to and including this year.</summary>
    public Amount TotalTaxRefunds { get; init; }

    /// <summary>The sum of all taxes on payouts up to and including this year.</summary>
    public Amount TotalPayoutTax { get; init; }

    /// <summary>The sum of all net payouts up to and including this year.</summary>
    public Amount TotalNetPayouts { get; init; }

    /// <summary>
    /// How much more the pension has paid out after tax than the alternative, up to and including this year:
    /// <see cref="TotalNetPayouts"/> minus those of <see cref="Alternative"/>. Both routes cost the same, so a positive
    /// advantage is what the tax treatment of the pension is worth.
    /// </summary>
    public Amount Advantage { get; init; }

    /// <summary>
    /// Combines this result with the result of the year right after it, as
    /// <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/> does: the figures of every period
    /// result combine as <see cref="PeriodResult"/> describes, with the returns compounded over both years. Of the
    /// pension's own figures, <see cref="Contribution"/>, <see cref="Payout"/>, <see cref="DeductedContribution"/>,
    /// <see cref="TaxRefund"/>, <see cref="NetContribution"/>, <see cref="PayoutTax"/> and <see cref="NetPayout"/> are
    /// summed; the running totals and <see cref="Advantage"/> are <paramref name="next"/>'s; and the
    /// <see cref="Alternative"/> is combined the same way.
    /// </summary>
    /// <param name="next">The result of the year right after the ones this result covers.</param>
    /// <returns>A result that covers the years of both.</returns>
    protected override PensionPeriodResult Combine(PeriodResult next)
    {
        var later = (PensionPeriodResult)next;
        var alternative = new[] { Alternative, later.Alternative }.Summarize();
        return new PensionPeriodResult(base.Combine(next), alternative)
        {
            Contribution = Contribution + later.Contribution,
            Payout = Payout + later.Payout,
            TotalContributions = later.TotalContributions,
            TotalPayouts = later.TotalPayouts,
            DeductedContribution = DeductedContribution + later.DeductedContribution,
            TaxRefund = TaxRefund + later.TaxRefund,
            NetContribution = NetContribution + later.NetContribution,
            PayoutTax = PayoutTax + later.PayoutTax,
            NetPayout = NetPayout + later.NetPayout,
            TotalTaxRefunds = later.TotalTaxRefunds,
            TotalPayoutTax = later.TotalPayoutTax,
            TotalNetPayouts = later.TotalNetPayouts,
            Advantage = later.Advantage,
        };
    }
}
