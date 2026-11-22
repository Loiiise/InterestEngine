using InterestEngine.Pension;

namespace InterestEngine.Plan;

/// <summary>
/// A pension of a plan (lijfrente), run on a <see cref="PensionCalculator"/>. It runs from the first year of the plan, so
/// its accumulation and payout years are years of the plan, and a <see cref="ContributeToPension"/> pays its
/// contributions.
/// </summary>
/// <remarks>
/// <para>
/// The pension calculates a year at a time, at the end of every year of the plan: with the contribution paid at the start
/// of the year, and with the return and the inflation of the year's months compounded, which is the annual rate itself
/// while it stays the same all year. In a payout year its payout comes into cash at the end of the year. Between year ends
/// the plan values it at what it held plus the return of the months so far.
/// </para>
/// <para>
/// The plan decides every contribution, so the pension plans none of its own, and it shares the plan's inflation. A plan
/// can hold several, as one person can have more than one.
/// </para>
/// </remarks>
public sealed record PensionAccount : PlanAccount<PensionPeriodResult>
{
    /// <summary>
    /// The pension's settings: its return, fixed or a range, and its accumulation and payout years. It must leave its
    /// contribution, contribution increase and contribution inflation linkage at 0, and its inflation and taxation
    /// unset. In a taxed plan its contributions are deducted and its payouts taxed in the income tax of its holder,
    /// together with every other pension of that holder.
    /// </summary>
    public required PensionOptions Options { get; init; }

    /// <summary>What the pension holds at the start of the plan. It must be 0 or more; 0 unless set.</summary>
    public decimal StartingBalance { get; init; }

    /// <summary>
    /// Whether the pension is the fiscal partner's (<see cref="PlanOptions.FiscalPartner"/>): its contributions are then
    /// deducted, up to the partner's own deduction limit, and its payouts taxed, in the partner's income tax.
    /// <see langword="false"/> (the default) makes it the pension of the person of <see cref="PlanOptions.Taxation"/>. A
    /// pension of the partner needs a plan with a partner.
    /// </summary>
    public bool HeldByPartner { get; init; }
}
