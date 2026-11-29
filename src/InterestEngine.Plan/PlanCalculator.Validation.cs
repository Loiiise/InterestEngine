using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Plan;

public sealed partial class PlanCalculator
{
    /// <summary>Checks the plan.</summary>
    private static void Validate(PlanOptions options, IRateSelector? rateSelector)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Cash is null)
        {
            throw new ArgumentException("The cash options are null.", OptionsName);
        }

        if (options.Cash.Reserve < 0m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, options.Cash.Reserve, "The reserve is negative.");
        }

        // An untaxed plan ignores the asset classes, as an untaxed pot does.
        var taxation = options.Taxation;
        taxation?.Validate(OptionsName);
        if (taxation is not null)
        {
            ValidateJointCapitalTaxes(taxation.System);
        }

        ValidatePartner(options.FiscalPartner, taxation);
        if (taxation is not null && options.Cash.AssetClass is { } cashClass && !Enum.IsDefined(cashClass))
        {
            throw new ArgumentOutOfRangeException(OptionsName, cashClass, "The asset class of cash is not a defined value.");
        }

        var milestones = Items(options.Milestones, "milestones");
        ValidateCashFlow(options.CashFlow, milestones);
        if (options.CashFlow.NetIncomeFromTaxation && taxation is null)
        {
            throw new ArgumentException(
                "The cash flow takes the net income of the taxation, but the plan has no taxation.",
                OptionsName);
        }

        // Every account has a name of its own, mortgages included.
        var names = new HashSet<string>(StringComparer.Ordinal);
        var (pots, pensions, loans) = ValidateAccounts(options.Accounts, names);
        if (options.FiscalPartner is null && Array.Find(pensions, pension => pension.HeldByPartner) is { } held)
        {
            throw new ArgumentException(
                $"The pension \"{held.Name}\" is the fiscal partner's, but the plan has no fiscal partner.",
                OptionsName);
        }

        if (taxation is not null)
        {
            foreach (var pot in pots)
            {
                if (pot.Options.AssetClass is { } assetClass && !Enum.IsDefined(assetClass))
                {
                    throw new ArgumentOutOfRangeException(
                        OptionsName,
                        assetClass,
                        $"The asset class of \"{pot.Name}\" is not a defined value.");
                }
            }
        }

        var mortgages = ValidateHomesAndMilestones(options.Homes, milestones, pots, names);
        ValidateRules(options.Allocation, pots, pensions, milestones, taxation);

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
                || Array.Exists(pots, pot => pot.Options.AnnualInterestRate.IsRange)
                || Array.Exists(pensions, pension => pension.Options.AnnualInterestRate.IsRange)
                || Array.Exists(loans, loan => loan.Options.AnnualInterestRate.IsRange)
                || mortgages.Exists(mortgage => mortgage.Options.FollowUpAnnualInterestRate is { IsRange: true })))
        {
            throw new ArgumentException(RangeMessage, OptionsName);
        }
    }

    /// <summary>
    /// Checks that the rules on holdings can tax the household's holdings together (<see cref="TaxSystem.CapitalTaxOn"/>).
    /// Rules that differ are taxes of their own, except in a year with a debt rule: debts count against capital taxed as
    /// one, so then the rules may differ only in their deemed return, with one per asset class. And as the household keeps
    /// one pool of losses carried forward, two taxes that carry losses forward can't apply in the same year. The taxes on
    /// realized gains stay with each pot, so they aren't checked.
    /// </summary>
    private static void ValidateJointCapitalTaxes(TaxSystem system)
    {
        var rules = Enum.GetValues<AssetClass>()
            .SelectMany(assetClass => system.CapitalTaxes(assetClass)
                .Where(rule => rule.Base != CapitalTaxBase.RealizedGain)
                .Select(rule => (Class: assetClass, Rule: rule)))
            .ToArray();
        for (var first = 0; first < rules.Length; first++)
        {
            for (var second = first + 1; second < rules.Length; second++)
            {
                var (firstClass, firstRule) = rules[first];
                var (secondClass, secondRule) = rules[second];
                var from = Math.Max(firstRule.FromYear ?? int.MinValue, secondRule.FromYear ?? int.MinValue);
                var until = Math.Min(firstRule.UntilYear ?? int.MaxValue, secondRule.UntilYear ?? int.MaxValue);
                if (from > until)
                {
                    continue;
                }

                // Rules of two classes alike apart from their deemed return are one tax, as box 3 is.
                var alike = secondRule with
                {
                    FromYear = firstRule.FromYear,
                    UntilYear = firstRule.UntilYear,
                    DeemedReturn = firstRule.DeemedReturn,
                };
                if (firstClass != secondClass && alike == firstRule)
                {
                    continue;
                }

                if (system.Debts.Any(debts => (debts.FromYear ?? int.MinValue) <= until && (debts.UntilYear ?? int.MaxValue) >= from))
                {
                    throw new ArgumentException(
                        firstClass == secondClass
                            ? $"Two taxes on what {firstClass} holds apply in a year debts count in, where the household's holdings are taxed together with one per asset class."
                            : $"The taxes on what {firstClass} and {secondClass} hold differ in more than their deemed return in a year debts count in, where the household's holdings are taxed together with one allowance and one tariff.",
                        OptionsName);
                }

                if (firstRule.CarryForwardLosses && secondRule.CarryForwardLosses)
                {
                    throw new ArgumentException(
                        $"Two taxes on what the household holds carry losses forward in the same year ({firstClass} and {secondClass}), where it keeps one pool of losses.",
                        OptionsName);
                }
            }
        }
    }

    /// <summary>
    /// Checks the fiscal partner, if there is one: a valid taxation, next to the plan's, under the same system and from
    /// the same calendar year, as the partners file their taxes for the same years under the same rules.
    /// </summary>
    private static void ValidatePartner(Taxation? partner, Taxation? taxation)
    {
        if (partner is null)
        {
            return;
        }

        if (taxation is null)
        {
            throw new ArgumentException("The plan has a fiscal partner, but no taxation.", OptionsName);
        }

        partner.Validate(OptionsName);
        if (!Equals(partner.System, taxation.System))
        {
            throw new ArgumentException(
                "The fiscal partner is taxed under another system than the plan's taxation.",
                OptionsName);
        }

        if (partner.StartYear != taxation.StartYear)
        {
            throw new ArgumentException(
                "The fiscal partner's taxation starts in another year than the plan's.",
                OptionsName);
        }
    }

    /// <summary>Checks the cash flow and every item of it.</summary>
    private static void ValidateCashFlow(CashFlow? cashFlow, IReadOnlyList<Milestone> milestones)
    {
        if (cashFlow is null)
        {
            throw new ArgumentException("The cash flow is null.", OptionsName);
        }

        foreach (var item in Items(cashFlow.Income, "incomes"))
        {
            ValidateItem(item, "an income", milestones);
        }

        if (cashFlow.Rent is { } rent)
        {
            ValidateItem(rent, "the rent", milestones);
        }

        if (cashFlow.LivingCosts is { } livingCosts)
        {
            ValidateItem(livingCosts, "the living costs", milestones);
        }

        foreach (var item in Items(cashFlow.OtherExpenses, "other expenses"))
        {
            ValidateItem(item, "another expense", milestones);
        }
    }

    /// <summary>Checks one item of the cash flow.</summary>
    /// <param name="item">The item.</param>
    /// <param name="description">The item as the messages name it, such as "an income".</param>
    /// <param name="milestones">The milestones of the plan.</param>
    private static void ValidateItem(CashFlowItem item, string description, IReadOnlyList<Milestone> milestones)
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

        var window = $"The window of {description}, \"{item.Name}\",";
        ValidateMoment(item.From, milestones, milestones.Count, window);
        ValidateMoment(item.Until, milestones, milestones.Count, window);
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

    /// <summary>Checks the accounts and returns the pots, the pensions and the loans among them.</summary>
    private static (PotAccount[] Pots, PensionAccount[] Pensions, LoanAccount[] Loans) ValidateAccounts(
        IReadOnlyList<PlanAccount>? accounts,
        HashSet<string> names)
    {
        var pots = new List<PotAccount>();
        var pensions = new List<PensionAccount>();
        var loans = new List<LoanAccount>();
        foreach (var account in Items(accounts, "accounts"))
        {
            RequireName(account, names);
            switch (account)
            {
                case PotAccount pot:
                    ValidatePot(pot);
                    pots.Add(pot);
                    break;
                case PensionAccount pension:
                    ValidatePension(pension);
                    pensions.Add(pension);
                    break;
                case LoanAccount loan:
                    ValidateLoan(loan);
                    loans.Add(loan);
                    break;
                case MortgageAccount:
                    throw new ArgumentException(
                        $"The mortgage \"{account.Name}\" is one of the accounts, while a mortgage belongs to its home.",
                        OptionsName);
                default:
                    throw new ArgumentException(
                        $"The account \"{account.Name}\" is of a kind the plan doesn't know.",
                        OptionsName);
            }
        }

        return ([.. pots], [.. pensions], [.. loans]);
    }

    /// <summary>Checks that an account has a name, and that no other account has it.</summary>
    private static void RequireName(PlanAccount account, HashSet<string> names)
    {
        if (string.IsNullOrEmpty(account.Name))
        {
            throw new ArgumentException("The name of an account is missing.", OptionsName);
        }

        if (!names.Add(account.Name))
        {
            throw new ArgumentException($"Two accounts are named \"{account.Name}\".", OptionsName);
        }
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

    /// <summary>Checks the settings a loan needs in a plan; its engine checks the rest.</summary>
    private static void ValidateLoan(LoanAccount loan)
    {
        var options = loan.Options ?? throw new ArgumentException($"The loan \"{loan.Name}\" has no options.", OptionsName);
        if (options.Period != Period.Month)
        {
            throw new ArgumentException($"The loan \"{loan.Name}\" isn't monthly.", OptionsName);
        }

        if (options.AnnualInflationRate is not null)
        {
            throw new ArgumentException(
                $"The loan \"{loan.Name}\" has an inflation of its own, while it shares the plan's.",
                OptionsName);
        }

        if (loan.Principal <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                loan.Principal,
                $"The principal of the loan \"{loan.Name}\" is not positive.");
        }
    }

    /// <summary>Checks the settings a pension needs in a plan; its engine checks the rest.</summary>
    private static void ValidatePension(PensionAccount pension)
    {
        var options = pension.Options
            ?? throw new ArgumentException($"The pension \"{pension.Name}\" has no options.", OptionsName);
        if (options.Contribution != 0m || options.AnnualContributionIncrease != 0m || options.ContributionInflationLinkage != 0m)
        {
            throw new ArgumentException(
                $"The pension \"{pension.Name}\" plans contributions of its own, while the plan makes every contribution.",
                OptionsName);
        }

        if (options.AnnualInflationRate is not null)
        {
            throw new ArgumentException(
                $"The pension \"{pension.Name}\" has an inflation of its own, while it shares the plan's.",
                OptionsName);
        }

        if (options.Taxation is not null)
        {
            throw new ArgumentException(
                $"The pension \"{pension.Name}\" is taxed, while the pensions of a plan are untaxed.",
                OptionsName);
        }

        if (pension.StartingBalance < 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                pension.StartingBalance,
                $"The starting balance of the pension \"{pension.Name}\" is negative.");
        }
    }

    /// <summary>
    /// Checks the homes owned from the start and the milestones, with the homes they buy, and returns every mortgage.
    /// </summary>
    private static List<MortgageAccount> ValidateHomesAndMilestones(
        IReadOnlyList<Home>? homes,
        IReadOnlyList<Milestone> milestones,
        PotAccount[] pots,
        HashSet<string> names)
    {
        var homeNames = new HashSet<string>(StringComparer.Ordinal);
        var mortgages = new List<MortgageAccount>();
        var ownHomes = 0;
        foreach (var home in Items(homes, "homes"))
        {
            ValidateHome(home, isOwned: true, homeNames, names, mortgages);
            ownHomes += home.IsOwnHome ? 1 : 0;
        }

        var milestoneNames = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < milestones.Count; index++)
        {
            var milestone = milestones[index];
            if (string.IsNullOrEmpty(milestone.Name))
            {
                throw new ArgumentException("The name of a milestone is missing.", OptionsName);
            }

            if (!milestoneNames.Add(milestone.Name))
            {
                throw new ArgumentException($"Two milestones are named \"{milestone.Name}\".", OptionsName);
            }

            if (milestone.NotBefore is null)
            {
                throw new ArgumentException($"The milestone \"{milestone.Name}\" has no first month.", OptionsName);
            }

            ValidateMoment(milestone.NotBefore, milestones, index, $"The milestone \"{milestone.Name}\"");
            switch (milestone)
            {
                case Goal goal:
                    ValidateGoal(goal, pots);
                    break;
                case HomePurchase purchase:
                    ValidatePurchase(purchase, pots, homeNames, names, mortgages);
                    ownHomes += purchase.Home.IsOwnHome ? 1 : 0;
                    break;
                default:
                    throw new ArgumentException(
                        $"The milestone \"{milestone.Name}\" is of a kind the plan doesn't know.",
                        OptionsName);
            }
        }

        if (ownHomes > 1)
        {
            throw new ArgumentException(
                "The plan has more than one own home, while a home can't be sold.",
                OptionsName);
        }

        return mortgages;
    }

    /// <summary>Checks a home and its mortgages.</summary>
    /// <param name="home">The home.</param>
    /// <param name="isOwned">Whether the home is owned from the start, rather than bought.</param>
    /// <param name="homeNames">The names of the homes so far.</param>
    /// <param name="names">The names of the accounts so far.</param>
    /// <param name="mortgages">The mortgages so far, which this home's are added to.</param>
    private static void ValidateHome(
        Home home,
        bool isOwned,
        HashSet<string> homeNames,
        HashSet<string> names,
        List<MortgageAccount> mortgages)
    {
        if (string.IsNullOrEmpty(home.Name))
        {
            throw new ArgumentException("The name of a home is missing.", OptionsName);
        }

        if (!homeNames.Add(home.Name))
        {
            throw new ArgumentException($"Two homes are named \"{home.Name}\".", OptionsName);
        }

        if (home.Value < 0m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, home.Value, $"The value of the home \"{home.Name}\" is negative.");
        }

        if (home.YearlyCostShare < 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                home.YearlyCostShare,
                $"The yearly cost share of the home \"{home.Name}\" is negative.");
        }

        foreach (var mortgage in Items(home.Mortgages, $"mortgages of the home \"{home.Name}\""))
        {
            RequireName(mortgage, names);
            var options = mortgage.Options
                ?? throw new ArgumentException($"The mortgage \"{mortgage.Name}\" has no options.", OptionsName);
            if (options.AnnualInflationRate is not null)
            {
                throw new ArgumentException(
                    $"The mortgage \"{mortgage.Name}\" has an inflation of its own, while it shares the plan's.",
                    OptionsName);
            }

            if (options.Taxation is not null)
            {
                throw new ArgumentException(
                    $"The mortgage \"{mortgage.Name}\" is taxed, while the mortgages of a plan are untaxed.",
                    OptionsName);
            }

            // The value of the home counts, so a value of the mortgage's own would only disagree with it.
            if (options.HomeValue != 0m)
            {
                throw new ArgumentException(
                    $"The mortgage \"{mortgage.Name}\" has a home value of its own, while the value of its home counts.",
                    OptionsName);
            }

            if (mortgage.Principal is null && isOwned)
            {
                throw new ArgumentException(
                    $"The mortgage \"{mortgage.Name}\" of a home owned from the start has no principal: the debt it still owes.",
                    OptionsName);
            }

            if (mortgage.Principal is { } principal)
            {
                if (principal <= 0m)
                {
                    throw new ArgumentOutOfRangeException(
                        OptionsName,
                        principal,
                        $"The principal of the mortgage \"{mortgage.Name}\" is not positive.");
                }

                RequireRoomForParts(mortgage, principal);
            }

            mortgages.Add(mortgage);
        }
    }

    /// <summary>
    /// Checks that a mortgage borrows at least what its additional loan parts take, in money of the first year. Its engine
    /// checks the parts themselves.
    /// </summary>
    private static void RequireRoomForParts(MortgageAccount mortgage, decimal borrowed)
    {
        if (mortgage.Options.AdditionalParts is { } parts
            && parts.All(part => part is not null)
            && parts.Sum(part => part.Principal) > borrowed)
        {
            throw new ArgumentException(
                $"The mortgage \"{mortgage.Name}\" borrows less than its additional loan parts take.",
                OptionsName);
        }
    }

    /// <summary>Checks a <see cref="Goal"/>.</summary>
    private static void ValidateGoal(Goal goal, PotAccount[] pots)
    {
        var accounts = Items(goal.Accounts, $"pots of the goal \"{goal.Name}\"");
        if (accounts.Count == 0)
        {
            throw new ArgumentException($"The goal \"{goal.Name}\" counts no pots.", OptionsName);
        }

        var seen = new HashSet<PotAccount>();
        foreach (var pot in accounts)
        {
            RequireInPlan(pot, pots, $"The goal \"{goal.Name}\" counts");
            if (!seen.Add(pot))
            {
                throw new ArgumentException($"The goal \"{goal.Name}\" counts \"{pot.Name}\" twice.", OptionsName);
            }
        }

        if (goal.Amount < 0m)
        {
            throw new ArgumentOutOfRangeException(OptionsName, goal.Amount, $"The amount of the goal \"{goal.Name}\" is negative.");
        }
    }

    /// <summary>Checks a <see cref="HomePurchase"/> and the home it buys.</summary>
    private static void ValidatePurchase(
        HomePurchase purchase,
        PotAccount[] pots,
        HashSet<string> homeNames,
        HashSet<string> names,
        List<MortgageAccount> mortgages)
    {
        var home = purchase.Home
            ?? throw new ArgumentException($"The purchase \"{purchase.Name}\" has no home.", OptionsName);
        ValidateHome(home, isOwned: false, homeNames, names, mortgages);
        if (purchase.DownPaymentShare is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                purchase.DownPaymentShare,
                $"The down payment share of the purchase \"{purchase.Name}\" is not from 0 to 1.");
        }

        if (purchase.CostsShare < 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                purchase.CostsShare,
                $"The costs share of the purchase \"{purchase.Name}\" is negative.");
        }

        var paidFrom = Items(purchase.PaidFrom, $"pots the purchase \"{purchase.Name}\" pays from");
        var seen = new HashSet<PotAccount>();
        foreach (var pot in paidFrom)
        {
            RequireInPlan(pot, pots, $"The purchase \"{purchase.Name}\" pays from");
            if (!seen.Add(pot))
            {
                throw new ArgumentException($"The purchase \"{purchase.Name}\" pays from \"{pot.Name}\" twice.", OptionsName);
            }
        }

        if (paidFrom.Count == 0 && purchase.DownPaymentShare + purchase.CostsShare > 0m)
        {
            throw new ArgumentException(
                $"The purchase \"{purchase.Name}\" has own funds to pay and no pots to pay them from.",
                OptionsName);
        }

        if (home.Mortgages.Count == 0)
        {
            if (purchase.DownPaymentShare != 1m)
            {
                throw new ArgumentException(
                    $"The purchase \"{purchase.Name}\" has no mortgages, so it must pay the whole price.",
                    OptionsName);
            }

            return;
        }

        var rest = home.Mortgages.Where(mortgage => mortgage.Principal is null).ToList();
        if (rest.Count != 1)
        {
            throw new ArgumentException(
                $"Exactly one mortgage of the purchase \"{purchase.Name}\" leaves its principal unset, to borrow the rest of the price.",
                OptionsName);
        }

        // In money of the first year, as the principals follow the value of the home.
        var borrowed = home.Value * (1m - purchase.DownPaymentShare);
        var principals = home.Mortgages.Sum(mortgage => mortgage.Principal ?? 0m);
        if (principals > borrowed)
        {
            throw new ArgumentException(
                $"The mortgages of the purchase \"{purchase.Name}\" borrow more than the price leaves after the down payment.",
                OptionsName);
        }

        RequireRoomForParts(rest[0], borrowed - principals);
    }

    /// <summary>Checks the rules.</summary>
    private static void ValidateRules(
        IReadOnlyList<AllocationRule>? rules,
        PotAccount[] pots,
        PensionAccount[] pensions,
        IReadOnlyList<Milestone> milestones,
        Taxation? taxation)
    {
        foreach (var rule in Items(rules, "rules"))
        {
            if (rule.From is null || rule.Until is null)
            {
                throw new ArgumentException("The window of a rule has no start or end.", OptionsName);
            }

            ValidateMoment(rule.From, milestones, milestones.Count, "The window of a rule");
            ValidateMoment(rule.Until, milestones, milestones.Count, "The window of a rule");
            switch (rule)
            {
                case Save save:
                    ValidateSave(save, pots);
                    break;
                case Repay repay:
                    ValidateRepay(repay, pots);
                    break;
                case ContributeToPension contribution:
                    ValidateContribution(contribution, pots, pensions, taxation);
                    break;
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

    /// <summary>Checks a <see cref="ContributeToPension"/>.</summary>
    private static void ValidateContribution(
        ContributeToPension contribution,
        PotAccount[] pots,
        PensionAccount[] pensions,
        Taxation? taxation)
    {
        if (contribution.Account is null)
        {
            throw new ArgumentException("A ContributeToPension has no pension to contribute to.", OptionsName);
        }

        if (Array.IndexOf(pensions, contribution.Account) < 0)
        {
            throw new ArgumentException(
                $"A ContributeToPension contributes to \"{contribution.Account.Name}\", which isn't one of the plan's accounts.",
                OptionsName);
        }

        if (contribution.YearlyAmount is < 0m)
        {
            throw new ArgumentOutOfRangeException(
                OptionsName,
                contribution.YearlyAmount,
                "The yearly amount of a ContributeToPension is negative.");
        }

        if (contribution.YearlyAmount is null && taxation?.System.PensionDeductionLimit is null)
        {
            throw new ArgumentException(
                "A ContributeToPension without an amount contributes the most that can be deducted, but the plan has no "
                + "taxation whose system has a deduction limit.",
                OptionsName);
        }

        var seen = new HashSet<PotAccount>();
        foreach (var pot in Items(contribution.PaidFrom, "pots a ContributeToPension pays from"))
        {
            RequireInPlan(pot, pots, "A ContributeToPension pays from");
            if (!seen.Add(pot))
            {
                throw new ArgumentException($"A ContributeToPension pays from \"{pot.Name}\" twice.", OptionsName);
            }
        }
    }

    /// <summary>
    /// Checks that a moment waits for no milestone, or for one of the milestones before a position in the list.
    /// </summary>
    /// <param name="moment">The moment.</param>
    /// <param name="milestones">The milestones of the plan.</param>
    /// <param name="before">The number of milestones, from the first, it may wait for.</param>
    /// <param name="what">What the moment belongs to, as the message puts it, such as "The window of a rule".</param>
    private static void ValidateMoment(Moment moment, IReadOnlyList<Milestone> milestones, int before, string what)
    {
        if (moment.Milestone is not { } milestone)
        {
            return;
        }

        var index = -1;
        for (var candidate = 0; candidate < milestones.Count; candidate++)
        {
            if (milestones[candidate] == milestone)
            {
                index = candidate;
                break;
            }
        }

        if (index < 0)
        {
            throw new ArgumentException(
                $"{what} waits for \"{milestone.Name}\", which isn't one of the plan's milestones.",
                OptionsName);
        }

        if (index >= before)
        {
            throw new ArgumentException(
                $"{what} waits for \"{milestone.Name}\", which doesn't come before it in the milestones.",
                OptionsName);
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
