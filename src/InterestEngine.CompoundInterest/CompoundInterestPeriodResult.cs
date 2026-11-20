using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.CompoundInterest;

/// <summary>The outcome of one period of a <see cref="CompoundInterestCalculator"/>.</summary>
/// <remarks>
/// <see cref="Contribution"/> minus <see cref="Shortfall"/> is <see cref="PlannedContribution"/>, the contribution the
/// plan intended for the period. All three are deflated at the moment the contribution is due: by the price index at the
/// start of the period for <see cref="ContributionTiming.Start"/>, and at its end for <see cref="ContributionTiming.End"/>.
/// </remarks>
public sealed record CompoundInterestPeriodResult : PeriodResult
{
    /// <summary>Creates the result of a period from its figures.</summary>
    /// <param name="figures">The figures of the period.</param>
    [SetsRequiredMembers]
    public CompoundInterestPeriodResult(PeriodResult figures)
        : base(figures)
    {
    }

    /// <summary>
    /// The deposit (positive) or withdrawal (negative) the plan made in this period. It is part of
    /// <see cref="PeriodResult.Adjustment"/>, next to any adjustments passed in.
    /// </summary>
    public Amount Contribution { get; init; }

    /// <summary>
    /// The part of the planned withdrawal that could not be made because the balance ran out: 0 or positive. It is
    /// always 0 for a deposit.
    /// </summary>
    public Amount Shortfall { get; init; }

    /// <summary>
    /// The deposit (positive) or withdrawal (negative) the plan intended for this period:
    /// <see cref="CompoundInterestOptions.Contribution"/>, raised every year by
    /// <see cref="CompoundInterestOptions.AnnualContributionIncrease"/> and by the linked share of inflation.
    /// <see cref="Contribution"/> is what could be made of it. Next year's contribution is raised from this one, not
    /// from what could be made.
    /// </summary>
    public Amount PlannedContribution { get; init; }

    /// <summary>
    /// The capital tax settled in this period: 0 except in the last period of a tax year, and always 0 for an untaxed
    /// pot. A tax on what the pot holds is paid from the pot and is part of <see cref="PeriodResult.Adjustment"/>; a tax
    /// on realized gains is paid out of the year's withdrawals. Deflated at the end of the period.
    /// </summary>
    public Amount Tax { get; init; }

    /// <summary>The sum of <see cref="Tax"/> up to and including this period.</summary>
    public Amount TotalTax { get; init; }

    /// <summary>
    /// The tax still to pay on gains if the whole pot were withdrawn at the end of this period (latente belastingclaim),
    /// under the taxes on realized gains of the current year; 0 without them. Deflated at the end of the period.
    /// </summary>
    public Amount DeferredTax { get; init; }

    /// <summary>
    /// What the taxes on the pot remember after this period: its cost basis, the losses carried forward, the index of
    /// the tax amounts and the figures of the tax year so far. <see langword="null"/> for an untaxed pot.
    /// </summary>
    public CapitalTaxPosition? TaxPosition { get; init; }
}
