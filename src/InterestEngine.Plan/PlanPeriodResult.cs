using System.Diagnostics.CodeAnalysis;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// The outcome of one month of a <see cref="PlanCalculator"/>: the household's net worth, with cash and every account.
/// </summary>
/// <remarks>
/// <para>
/// The figures are those of the household's net worth (vermogen): cash plus every account, where a loan counts below zero.
/// <see cref="PeriodResult.Adjustment"/> is the money that came in from outside, net: <see cref="Income"/> minus
/// <see cref="Expenses"/>, plus the adjustments passed in. Money moved between cash and the accounts doesn't change it.
/// <see cref="PeriodResult.Interest"/> is the return of cash and every account together: their interest, minus the interest
/// charged on loans and on cash below zero.
/// </para>
/// <para>
/// <see cref="PeriodResult.InterestRate"/> is that return divided by the net worth it was earned on: the opening net worth
/// plus what came in at the start of the month. It is 0 when that is 0 or less, as a return on nothing, or on a debt, has
/// no rate. Every account shares the inflation, so the inflation and the price index are those of every account.
/// </para>
/// </remarks>
public sealed record PlanPeriodResult : PeriodResult
{
    /// <summary>Creates the result of a month from its figures, the result of cash and those of the accounts.</summary>
    /// <param name="figures">The figures of the household's net worth in the month.</param>
    /// <param name="cash">The result of the cash account in the month.</param>
    /// <param name="accounts">The results of the accounts in the month, in the order of the plan.</param>
    [SetsRequiredMembers]
    public PlanPeriodResult(PeriodResult figures, CompoundInterestPeriodResult cash, PlanAccountResults accounts)
        : base(figures)
    {
        Cash = cash;
        Accounts = accounts;
    }

    /// <summary>The income of the month: every income that applies. It comes in at the start of the month.</summary>
    public Amount Income { get; init; }

    /// <summary>
    /// The spending of the month, as a positive amount: the rent, the living costs and the other expenses that apply. It
    /// goes out at the start of the month. Repayments aren't spending, as they move money into a loan.
    /// </summary>
    public Amount Expenses { get; init; }

    /// <summary>The result of the cash account.</summary>
    public CompoundInterestPeriodResult Cash { get; init; }

    /// <summary>The result of every account, in the order of <see cref="PlanOptions.Accounts"/>.</summary>
    public PlanAccountResults Accounts { get; init; }

    /// <summary>The result the engine of an account reported this month.</summary>
    /// <typeparam name="TResult">The result of one period of the account's engine.</typeparam>
    /// <param name="account">The account.</param>
    /// <returns>
    /// The engine's result, or <see langword="null"/> in a month the engine didn't run. A pot's engine runs every month.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="account"/> is <see langword="null"/>.</exception>
    /// <exception cref="KeyNotFoundException"><paramref name="account"/> isn't one of the plan's accounts.</exception>
    public TResult? Of<TResult>(PlanAccount<TResult> account)
        where TResult : PeriodResult
    {
        ArgumentNullException.ThrowIfNull(account);
        return (TResult?)Accounts[account].EngineResult;
    }
}
