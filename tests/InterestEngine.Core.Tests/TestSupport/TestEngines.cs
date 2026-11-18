using System.Diagnostics.CodeAnalysis;

namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>A result with an extra figure, the way a specialised engine would extend <see cref="PeriodResult"/>.</summary>
internal sealed record ContributionPeriodResult : PeriodResult
{
    [SetsRequiredMembers]
    public ContributionPeriodResult(PeriodResult result)
        : base(result)
    {
    }

    public decimal ScheduledContribution { get; init; }
}

/// <summary>
/// A test-only engine that deposits a fixed contribution at the start of every period, and records every
/// <see cref="PeriodContext"/> it is given and every call to CreateResult.
/// </summary>
internal sealed class ContributionEngine(
    InterestEngineOptions options,
    decimal contribution,
    IRateSelector? rateSelector = null)
    : InterestEngineBase<ContributionPeriodResult>(options, rateSelector)
{
    public List<PeriodContext> Contexts { get; } = [];

    /// <summary>What every call to CreateResult was given, in order.</summary>
    public List<(PeriodResult Figures, PeriodContext Context, PeriodAdjustment Scheduled)> CreatedResults { get; } = [];

    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context)
    {
        Contexts.Add(context);
        return new PeriodAdjustment(AtStart: contribution, AtEnd: 0m);
    }

    protected override ContributionPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled)
    {
        CreatedResults.Add((result, context, scheduled));
        return new(result) { ScheduledContribution = contribution };
    }
}

/// <summary>
/// A test-only interest-only loan: it pays each period's interest at the end of the period, so the balance never
/// changes, whatever the rate.
/// </summary>
internal sealed class InterestOnlyLoanEngine(InterestEngineOptions options, IRateSelector? rateSelector = null)
    : InterestEngineBase<PeriodResult>(options, rateSelector)
{
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context) =>
        new(AtStart: 0m, AtEnd: -(context.OpeningBalance * context.InterestRate));

    protected override PeriodResult CreateResult(PeriodResult result, PeriodContext context, PeriodAdjustment scheduled) =>
        result;
}
