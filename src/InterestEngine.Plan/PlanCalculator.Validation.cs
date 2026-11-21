using InterestEngine.Core;

namespace InterestEngine.Plan;

public sealed partial class PlanCalculator
{
    /// <summary>Checks the plan.</summary>
    private static void Validate(PlanOptions options, IRateSelector? rateSelector)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Homes is not { Count: 0 } || options.Milestones is not { Count: 0 })
        {
            throw new NotImplementedException();
        }

        if (options.Cash is null)
        {
            throw new ArgumentException("The cash options are null.", OptionsName);
        }

        if (options.Cash.Reserve < 0m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, options.Cash.Reserve, "The reserve is negative.");
        }

        ValidateCashFlow(options.CashFlow);
        var pots = ValidateAccounts(options.Accounts);
        ValidateRules(options.Allocation, pots);

        var withdrawals = new HashSet<PotAccount>();
        foreach (var pot in Items(options.Withdrawals, "withdrawals"))
        {
            RequireInPlan(pot, pots, "The withdrawals take from");
            if (!withdrawals.Add(pot))
            {
                throw new ArgumentException($"The withdrawals take from \"{pot.Name}\" twice.", OptionsName);
            }
        }

        // The path would reject a range too, but only in the first month.
        if (rateSelector is null
            && (options.Cash.AnnualInterestRate.IsRange
                || options.AnnualInflationRate is { IsRange: true }
                || Array.Exists(pots, pot => pot.Options.AnnualInterestRate.IsRange)))
        {
            throw new ArgumentException(RangeMessage, OptionsName);
        }
    }

    /// <summary>Checks the cash flow and every item of it.</summary>
    private static void ValidateCashFlow(CashFlow? cashFlow)
    {
        if (cashFlow is null)
        {
            throw new ArgumentException("The cash flow is null.", OptionsName);
        }

        foreach (var item in Items(cashFlow.Income, "incomes"))
        {
            ValidateItem(item, "an income");
        }

        if (cashFlow.Rent is { } rent)
        {
            ValidateItem(rent, "the rent");
        }

        if (cashFlow.LivingCosts is { } livingCosts)
        {
            ValidateItem(livingCosts, "the living costs");
        }

        foreach (var item in Items(cashFlow.OtherExpenses, "other expenses"))
        {
            ValidateItem(item, "another expense");
        }
    }

    /// <summary>Checks one item of the cash flow.</summary>
    /// <param name="item">The item.</param>
    /// <param name="description">The item as the messages name it, such as "an income".</param>
    private static void ValidateItem(CashFlowItem item, string description)
    {
        if (string.IsNullOrEmpty(item.Name))
        {
            throw new ArgumentException($"The name of {description} is missing.", OptionsName);
        }

        if (item.MonthlyAmount < 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                item.MonthlyAmount,
                $"The amount of {description}, \"{item.Name}\", is negative.");
        }

        if (item.From is null || item.Until is null)
        {
            throw new ArgumentException($"The window of {description}, \"{item.Name}\", has no start or end.", OptionsName);
        }

        if (item.RealTarget is not { } target)
        {
            return;
        }

        if (target.MonthlyAmount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                target.MonthlyAmount,
                $"The real target of {description}, \"{item.Name}\", is not positive.");
        }

        if (target.Years < 1)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                target.Years,
                $"The real target of {description}, \"{item.Name}\", takes fewer than one year.");
        }

        if (item.MonthlyAmount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                item.MonthlyAmount,
                $"The amount of {description}, \"{item.Name}\", is not positive, so it can't grow to a real target.");
        }

        if (item.Indexation != Indexation.Inflation)
        {
            throw new ArgumentException(
                $"{char.ToUpperInvariant(description[0])}{description[1..]}, \"{item.Name}\", has a real target, so it "
                + "follows inflation in full and leaves its indexation as it is.",
                OptionsName);
        }
    }

    /// <summary>Checks the accounts and returns them as the pots they are.</summary>
    private static PotAccount[] ValidateAccounts(IReadOnlyList<PlanAccount>? accounts)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var pots = new List<PotAccount>();
        foreach (var account in Items(accounts, "accounts"))
        {
            if (string.IsNullOrEmpty(account.Name))
            {
                throw new ArgumentException("The name of an account is missing.", OptionsName);
            }

            if (!names.Add(account.Name))
            {
                throw new ArgumentException($"Two accounts are named \"{account.Name}\".", OptionsName);
            }

            if (account is PensionAccount or MortgageAccount)
            {
                throw new NotImplementedException();
            }

            if (account is not PotAccount pot)
            {
                throw new ArgumentException(
                    $"The account \"{account.Name}\" is of a kind the plan doesn't know.",
                    OptionsName);
            }

            ValidatePot(pot);
            pots.Add(pot);
        }

        return [.. pots];
    }

    /// <summary>Checks the settings a pot needs in a plan; its engine checks the rest.</summary>
    private static void ValidatePot(PotAccount pot)
    {
        var options = pot.Options ?? throw new ArgumentException($"The pot \"{pot.Name}\" has no options.", OptionsName);
        if (options.Period != Period.Month)
        {
            throw new ArgumentException($"The pot \"{pot.Name}\" isn't monthly.", OptionsName);
        }

        if (options.Contribution != 0m || options.AnnualContributionIncrease != 0m || options.ContributionInflationLinkage != 0m)
        {
            throw new ArgumentException(
                $"The pot \"{pot.Name}\" makes contributions of its own, while the plan makes every deposit and withdrawal.",
                OptionsName);
        }

        if (options.AnnualInflationRate is not null)
        {
            throw new ArgumentException(
                $"The pot \"{pot.Name}\" has an inflation of its own, while it shares the plan's.",
                OptionsName);
        }

        if (options.Taxation is not null)
        {
            throw new ArgumentException($"The pot \"{pot.Name}\" is taxed, while the pots of a plan are untaxed.", OptionsName);
        }
    }

    /// <summary>Checks the rules.</summary>
    private static void ValidateRules(IReadOnlyList<AllocationRule>? rules, PotAccount[] pots)
    {
        foreach (var rule in Items(rules, "rules"))
        {
            if (rule.From is null || rule.Until is null)
            {
                throw new ArgumentException("The window of a rule has no start or end.", OptionsName);
            }

            switch (rule)
            {
                case Save save:
                    ValidateSave(save, pots);
                    break;
                case Repay repay:
                    ValidateRepay(repay, pots);
                    break;
                case ContributeToPension:
                    throw new NotImplementedException();
                default:
                    throw new ArgumentException("A rule is of a kind the plan doesn't know.", OptionsName);
            }
        }
    }

    /// <summary>Checks a <see cref="Save"/>.</summary>
    private static void ValidateSave(Save save, PotAccount[] pots)
    {
        if (save.Account is null)
        {
            throw new ArgumentException("A Save has no pot to save into.", OptionsName);
        }

        RequireInPlan(save.Account, pots, "A Save saves into");
        if (save.Share is <= 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, save.Share, "The share of a Save is not above 0 and at most 1.");
        }

        if (save.MonthlyAmount < 0m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, save.MonthlyAmount, "The amount of a Save is negative.");
        }

        if (save.Target < 0m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, save.Target, "The target of a Save is negative.");
        }

        var paidFrom = Items(save.PaidFrom, "pots a Save pays from");
        if (paidFrom.Count > 0 && save.MonthlyAmount is null && save.Target is null)
        {
            throw new ArgumentException(
                "A Save pays from pots without an amount or a target, so it would take all they hold.",
                OptionsName);
        }

        var seen = new HashSet<PotAccount>();
        foreach (var pot in paidFrom)
        {
            RequireInPlan(pot, pots, "A Save pays from");
            if (pot == save.Account)
            {
                throw new ArgumentException($"A Save pays from \"{pot.Name}\", the pot it saves into.", OptionsName);
            }

            if (!seen.Add(pot))
            {
                throw new ArgumentException($"A Save pays from \"{pot.Name}\" twice.", OptionsName);
            }
        }
    }

    /// <summary>Checks a <see cref="Repay"/>.</summary>
    private static void ValidateRepay(Repay repay, PotAccount[] pots)
    {
        if (repay.Account is null)
        {
            throw new ArgumentException("A Repay has no loan to pay off.", OptionsName);
        }

        RequireInPlan(repay.Account, pots, "A Repay pays off");
        if (repay.MonthlyAmount <= 0m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, repay.MonthlyAmount, "The repayment of a Repay is not positive.");
        }
    }

    /// <summary>Checks that a pot is one of the plan's accounts.</summary>
    /// <param name="pot">The pot.</param>
    /// <param name="pots">The accounts of the plan.</param>
    /// <param name="role">What names the pot, as the message puts it, such as "A Save saves into".</param>
    private static void RequireInPlan(PotAccount pot, PotAccount[] pots, string role)
    {
        if (Array.IndexOf(pots, pot) < 0)
        {
            throw new ArgumentException($"{role} \"{pot.Name}\", which isn't one of the plan's accounts.", OptionsName);
        }
    }

    /// <summary>Checks that a list and every item in it are there, and returns the list.</summary>
    /// <param name="items">The list.</param>
    /// <param name="description">What the list holds, as the messages name it, such as "incomes".</param>
    private static IReadOnlyList<T> Items<T>(IReadOnlyList<T>? items, string description)
        where T : class
    {
        if (items is null)
        {
            throw new ArgumentException($"The {description} are null.", OptionsName);
        }

        foreach (var item in items)
        {
            if (item is null)
            {
                throw new ArgumentException($"One of the {description} is null.", OptionsName);
            }
        }

        return items;
    }
}
