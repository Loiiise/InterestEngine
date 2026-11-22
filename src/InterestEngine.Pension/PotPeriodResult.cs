using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Pension;

/// <summary>
/// The outcome of one year of one route of a <see cref="PensionCalculator"/>: the pension pot or the alternative.
/// </summary>
/// <remarks>
/// The balances are what the pot holds, and <see cref="PeriodResult.Interest"/> is its return.
/// <see cref="PeriodResult.Adjustment"/> is <see cref="Contribution"/> minus <see cref="Payout"/>, minus a tax on what
/// the pot holds, plus the adjustments passed in. The contribution is made at the start of the year, so it is deflated by
/// the price index at the start of the year; the payout and the taxes are paid at the end, so they are deflated by the
/// price index at the end.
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

    /// <summary>
    /// The capital tax the route paid in the year: a tax on what it holds, paid from the pot before the payout, and a tax
    /// on realized gains, paid out of the payout. Only the alternative of a taxed pension pays it.
    /// </summary>
    public Amount Tax { get; init; }

    /// <summary>The sum of all capital taxes up to and including this year.</summary>
    public Amount TotalTax { get; init; }

    /// <summary>The payout after the tax on the gains it realized: <see cref="Payout"/> minus that tax.</summary>
    public Amount NetPayout { get; init; }

    /// <summary>The sum of all net payouts up to and including this year.</summary>
    public Amount TotalNetPayouts { get; init; }

    /// <summary>
    /// The tax still to pay on gains if the whole pot were paid out at the end of the year (latente belastingclaim), under
    /// the taxes on realized gains of the year; 0 without them.
    /// </summary>
    public Amount DeferredTax { get; init; }

    /// <summary>
    /// What the capital taxes of the route remember after the year: its cost basis, the losses carried forward, the index
    /// of the tax amounts and the figures of the year. <see langword="null"/> for a route that isn't taxed.
    /// </summary>
    public CapitalTaxPosition? TaxPosition { get; init; }

    /// <summary>
    /// Combines this result with the result of the year right after it, as
    /// <see cref="PeriodResultExtensions.Summarize{TResult}(IEnumerable{TResult})"/> does: the figures of every period
    /// result combine as <see cref="PeriodResult"/> describes, with the returns compounded over both years. Of the
    /// route's own figures, <see cref="Contribution"/>, <see cref="Payout"/>, <see cref="Tax"/> and
    /// <see cref="NetPayout"/> are summed; the running totals, <see cref="DeferredTax"/> and <see cref="TaxPosition"/>
    /// are <paramref name="next"/>'s.
    /// </summary>
    /// <param name="next">The result of the year right after the ones this result covers.</param>
    /// <returns>A result that covers the years of both.</returns>
    protected override PotPeriodResult Combine(PeriodResult next)
    {
        var later = (PotPeriodResult)next;
        return new PotPeriodResult(base.Combine(next))
        {
            Contribution = Contribution + later.Contribution,
            Payout = Payout + later.Payout,
            TotalContributions = later.TotalContributions,
            TotalPayouts = later.TotalPayouts,
            Tax = Tax + later.Tax,
            TotalTax = later.TotalTax,
            NetPayout = NetPayout + later.NetPayout,
            TotalNetPayouts = later.TotalNetPayouts,
            DeferredTax = later.DeferredTax,
            TaxPosition = later.TaxPosition,
        };
    }
}
