using System.Diagnostics.CodeAnalysis;
using InterestEngine.Core;

namespace InterestEngine.CompoundInterest;

/// <summary>The outcome of one period of a <see cref="CompoundInterestCalculator"/>.</summary>
/// <remarks>
/// <see cref="Contribution"/> minus <see cref="Shortfall"/> is the contribution the plan intended for the period. Both
/// are deflated at the moment the contribution is due: by the price index at the start of the period for
/// <see cref="ContributionTiming.Start"/>, and at its end for <see cref="ContributionTiming.End"/>.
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
}
