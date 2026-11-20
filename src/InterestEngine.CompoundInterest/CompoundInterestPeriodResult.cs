using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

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
}
