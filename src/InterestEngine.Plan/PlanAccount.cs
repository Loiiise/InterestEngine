using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// An account of a plan besides cash: a <see cref="PotAccount"/> of savings, investments or a loan, a
/// <see cref="LoanAccount"/> with a term or a fixed payment, a <see cref="PensionAccount"/>, or the
/// <see cref="MortgageAccount"/> of a home.
/// </summary>
/// <remarks>
/// Every account runs on the engine of its kind, and its name tells it apart in the plan and in the results: no two
/// accounts share one, mortgages included. A plan can hold any number of accounts of every kind.
/// </remarks>
public abstract record PlanAccount
{
    private protected PlanAccount()
    {
    }

    /// <summary>The name of the account, unique in the plan, such as "Spaarrekening".</summary>
    public required string Name { get; init; }
}

/// <summary>An account of a plan whose engine reports a <typeparamref name="TResult"/> for every month it runs.</summary>
/// <typeparam name="TResult">The result of one period of the account's engine.</typeparam>
public abstract record PlanAccount<TResult> : PlanAccount
    where TResult : PeriodResult
{
    private protected PlanAccount()
    {
    }
}
