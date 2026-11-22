using InterestEngine.CompoundInterest;
using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// A pot of a plan, run on a <see cref="CompoundInterestCalculator"/>: savings or investments, or a loan when it holds
/// less than nothing.
/// </summary>
/// <remarks>
/// <para>
/// The plan decides every deposit and withdrawal, so the pot makes no contributions of its own, and it shares the plan's
/// inflation. Its options set its rate, fixed or a range, and how that rate turns into a monthly one.
/// </para>
/// <para>
/// A loan is a pot that starts below zero: it is charged interest on what it owes, and every deposit pays part of it off. A
/// <see cref="Repay"/> makes such a deposit every month until the loan is paid off. The plan never withdraws from a pot
/// below zero.
/// </para>
/// </remarks>
public sealed record PotAccount : PlanAccount<CompoundInterestPeriodResult>
{
    /// <summary>
    /// The pot's settings: its rate, fixed or a range, and its interest rate convention. It must be monthly
    /// (<see cref="Period.Month"/>), leave its contribution, contribution increase and contribution inflation linkage at 0,
    /// and leave its inflation and taxation unset. In a taxed plan its <see cref="CompoundInterestOptions.AssetClass"/>
    /// makes it one of the household's holdings in the taxes on capital of <see cref="PlanOptions.Taxation"/>, and decides
    /// the taxes on the gains its withdrawals realize. Without one it is untaxed, and a debt in those taxes in a year it
    /// starts below zero, as a loan does.
    /// </summary>
    public required CompoundInterestOptions Options { get; init; }

    /// <summary>What the pot holds at the start of the plan; below zero for a loan. 0 unless set.</summary>
    public decimal StartingBalance { get; init; }
}
