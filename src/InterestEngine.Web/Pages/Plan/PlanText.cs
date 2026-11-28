using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Runner;
using InterestEngine.Tax;
using InterestEngine.Web.Formatting;
using InterestEngine.Web.Localization;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Pages.Plan;

/// <summary>
/// The words the plan builder writes about a plan's items: the one-line summaries, the names of the items a setting or a
/// reference belongs to (for the checks and for "used by"), and when something applies.
/// </summary>
public sealed partial class PlanText(PlanSettings plan, IStringLocalizer<UiText> L)
{
    private Currency Currency => plan.Currency;

    private string Money(decimal amount) => Formats.Money(amount, Currency);

    private static string Encode(string text) => WebUtility.HtmlEncode(text);

    /// <summary>A moment in words: "March 2027", "2030", or a milestone's name.</summary>
    public string Moment(MomentSetting moment) => moment.Kind switch
    {
        MomentKind.Month => new DateTime(Math.Clamp(moment.Year, 1, 9999), Math.Clamp(moment.Month, 1, 12), 1).ToString("MMMM yyyy", CultureInfo.CurrentCulture),
        MomentKind.Year => moment.Year.ToString(CultureInfo.InvariantCulture),
        MomentKind.Milestone => plan.Milestones.FirstOrDefault(milestone => milestone.Id == moment.MilestoneId)?.Name ?? L["A milestone"].ToLowerFirst(),
        _ => "",
    };

    /// <summary>When something applies: "always", "from 2030", "until Huis gekocht", or both.</summary>
    public string Window(MomentSetting from, MomentSetting until)
    {
        var start = from.Kind == MomentKind.Start ? null : Moment(from);
        var end = until.Kind == MomentKind.Never ? null : Moment(until);
        return (start, end) switch
        {
            (null, null) => L["always"],
            ({ } s, null) => L["from {0}", s],
            (null, { } e) => L["until {0}", e],
            ({ } s, { } e) => L["from {0} until {1}", s, e],
        };
    }

    /// <summary>How an amount grows, in a few words.</summary>
    public string Growth(GrowthSetting growth) => growth.Kind switch
    {
        GrowthKind.Stays => L["Stays the same"].ToLowerFirst(),
        GrowthKind.FollowsInflation => L["Rises with prices"].ToLowerFirst(),
        _ => L["rises {0} a year", Formats.Percent(growth.AnnualIncrease)],
    };

    /// <summary>A rate in words: "about 2% a year (1–3%)", or "7% a year".</summary>
    public string Rate(RateSetting rate) => rate.IsFixed
        ? L["{0} a year", Formats.Percent(rate.Minimum)]
        : L["about {0} a year ({1}–{2})", Formats.Percent(rate.Expected), Formats.Percent(rate.Minimum).TrimEnd('%'), Formats.Percent(rate.Maximum)];

    public string CashFlow(CashFlowSetting item, string? extra = null) =>
        string.Join(" · ", new[] { L["{0} a month", Money(item.MonthlyAmount)].Value + ", " + Growth(item.Growth), Window(item.From, item.Until), extra }.Where(part => !string.IsNullOrEmpty(part)));

    public string Taxpayer(TaxpayerSetting taxpayer) => string.Join(" · ", new[]
    {
        taxpayer.Incomes.Count == 0 ? L["no income"].Value : L["gross {0} a year", string.Join(" + ", taxpayer.Incomes.Select(income => Money(income.Amount)))].Value,
        taxpayer.StatePensionYear is { } year ? L["state pension from {0}", year].Value : L["state pension age: not set"].Value,
        taxpayer.PensionAccrual > 0m ? L["{0} pension built up elsewhere", Money(taxpayer.PensionAccrual)].Value : L["no pension built up elsewhere"].Value,
    });

    public string Cash(CashSetting cash) => string.Join(" · ", new[]
    {
        L["{0} interest", Rate(cash.InterestRate)].Value,
        L["keeps a reserve of {0} before saving", Money(cash.Reserve)].Value,
        plan.Taxed ? (cash.AssetClass is { } assetClass ? L["box 3: {0}", ClassName(assetClass)].Value : L["untaxed in box 3"].Value) : null,
    }.Where(part => part is not null));

    public string ClassName(AssetClass assetClass) => assetClass switch
    {
        AssetClass.Savings => L["Savings"].ToLowerFirst(),
        AssetClass.Investments => L["Investments"].ToLowerFirst(),
        AssetClass.RealEstate => L["Real estate"].ToLowerFirst(),
        _ => assetClass.ToString(),
    };

    /// <summary>What kind an account is, for its pill.</summary>
    public string Kind(AccountSetting account) => account switch
    {
        PotSetting { AssetClass: AssetClass.Investments } => L["Investments"].ToLowerFirst(),
        PotSetting => L["Savings"].ToLowerFirst(),
        LoanAccountSetting => L["Loan"].ToLowerFirst(),
        DebtSetting => L["Debt"].ToLowerFirst(),
        PensionAccountSetting { HeldByPartner: true } => L["pension · your partner's"],
        PensionAccountSetting => L["pension · yours"],
        _ => "",
    };

    public string Account(AccountSetting account)
    {
        var uses = UsesOf(account.Id);
        var used = uses.Count > 0 ? L["used by {0}", string.Join(", ", uses)].Value : null;
        var text = account switch
        {
            PotSetting pot => string.Join(" · ", new[]
            {
                Rate(pot.Return), L["starts at {0}", Money(pot.StartingBalance)].Value,
                plan.Taxed ? (pot.AssetClass is { } assetClass ? L["box 3: {0}", ClassName(assetClass)].Value : L["untaxed in box 3"].Value) : null,
            }.Where(part => part is not null)),
            LoanAccountSetting loan => string.Join(" · ", new string[]
            {
                L["{0} owed now", Money(loan.Principal)], L["{0} (JKP)", Rate(loan.InterestRate)],
                loan.RepaymentType == LoanRepaymentType.FixedPayment ? L["{0} a month until it's paid off", Money(loan.Payment ?? 0m)] : L["{0} over {1} months", LoanType(loan.RepaymentType), loan.TermInMonths],
                L["pays itself from cash"],
            }),
            DebtSetting debt => string.Join(" · ", new string[] { L["{0} owed now", Money(debt.Owed)], L["repaid by {0} a month", Money(debt.MonthlyRepayment)], Rate(debt.InterestRate) }),
            PensionAccountSetting pension => string.Join(" · ", new string[]
            {
                Rate(pension.Return), L["{0} years of saving from {1}, then {2} years of payouts", pension.AccumulationYears, plan.StartYear, pension.PayoutYears],
            }),
            _ => "",
        };
        return used is null ? text : $"{text} · {used}";
    }

    public string LoanType(LoanRepaymentType type) => type switch
    {
        LoanRepaymentType.Linear => L["Linear"].ToLowerFirst(),
        LoanRepaymentType.InterestOnly => L["Interest-only"].ToLowerFirst(),
        LoanRepaymentType.FixedPayment => L["a fixed amount"],
        _ => L["Annuity"].ToLowerFirst(),
    };

    public string Home(HomeSetting home, bool bought) => string.Join(" · ", new string[]
    {
        bought ? L["{0} (in money of {1}), its value {2}", Money(home.Value), plan.StartYear, Growth(home.ValueGrowth)] : L["{0} now, its value {1}", Money(home.Value), Growth(home.ValueGrowth)],
        L["running costs {0} of the value a year", Formats.Percent(home.YearlyCostShare)],
        home.Mortgages.Count switch { 0 => L["no mortgage"], 1 => L["1 mortgage"], var count => L["{0} mortgages", count] },
    });

    public string Goal(GoalSetting goal) => string.Join(" · ", new[]
    {
        (goal.AccountIds.Count == 1 ? L["{0} holds {1} ({2})", Names(goal.AccountIds), Money(goal.Amount), Growth(goal.AmountGrowth)] : L["{0} hold {1} ({2})", Names(goal.AccountIds), Money(goal.Amount), Growth(goal.AmountGrowth)]).Value,
        goal.NotBefore.Kind == MomentKind.Start ? null : L["not before {0}", Moment(goal.NotBefore)].Value,
    }.Where(part => part is not null));

    public string Purchase(PurchaseSetting purchase) => string.Join(" · ", new[]
    {
        (purchase.PaidFromIds.Count == 1 ? L["once {0} holds the money you need", Names(purchase.PaidFromIds)] : L["once {0} hold the money you need", Names(purchase.PaidFromIds)]).Value,
        purchase.NotBefore.Kind == MomentKind.Start ? null : L["not before {0}", Moment(purchase.NotBefore)].Value,
        L["edited under Homes"].Value,
    }.Where(part => part is not null));

    public string RuleTitle(RuleSetting rule) => rule switch
    {
        SaveSetting save => L["Save into {0}", NameOf(save.AccountId)],
        ContributeSetting contribution => L["Pay into {0}", NameOf(contribution.PensionId)],
        _ => "",
    };

    public string Rule(RuleSetting rule) => rule switch
    {
        SaveSetting save => string.Join(" · ", new[]
        {
            save.Share == 1m ? L["everything above the reserve"].Value : L["{0} of what's above the reserve", Formats.Percent(save.Share)].Value,
            save.MonthlyAmount is { } amount ? L["at most {0} a month", Money(amount)].Value : null,
            save.Target is { } target ? L["until it holds {0}", Money(target)].Value : null,
            Window(save.From, save.Until),
            save.PaidFromIds.Count > 0 ? L["also from {0} when cash is short", Names(save.PaidFromIds)].Value : null,
        }.Where(part => part is not null)),
        ContributeSetting contribution => string.Join(" · ", new[]
        {
            contribution.YearlyAmount is { } amount ? L["{0} each January", Money(amount)].Value : L["as much as you may with tax back (jaarruimte), each January"].Value,
            Window(contribution.From, contribution.Until),
            contribution.PaidFromIds.Count > 0 ? L["also from {0} when cash is short", Names(contribution.PaidFromIds)].Value : null,
        }.Where(part => part is not null)),
        _ => "",
    };

    public string NameOf(string id) =>
        plan.Accounts.FirstOrDefault(account => account.Id == id)?.Name
        ?? plan.Milestones.FirstOrDefault(milestone => milestone.Id == id)?.Name
        ?? (string.IsNullOrEmpty(id) ? L["nothing yet"] : id);

    public string Names(IEnumerable<string> ids)
    {
        var names = ids.Select(NameOf).ToList();
        return names.Count == 0 ? L["no pots yet"] : string.Join(", ", names);
    }

    /// <summary>What refers to an account or milestone, in words, for "used by" and the question before removing it.</summary>
    public IReadOnlyList<string> UsesOf(string id) => [.. plan.UsesOf(id).Select(ItemOf).Distinct()];

    /// <summary>The item a setting's path belongs to, in words: "Autolening", "rule 2", "the withdrawals".</summary>
    public string ItemOf(string path)
    {
        var match = ItemPattern().Match(path);
        var list = match.Groups["list"].Value;
        var index = match.Groups["index"].Success ? int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture) : -1;
        string? At<T>(List<T> items, Func<T, string> name) => index >= 0 && index < items.Count ? name(items[index]) : null;
        var item = list switch
        {
            "Accounts" => At(plan.Accounts, account => account.Name),
            "Milestones" => At(plan.Milestones, milestone => milestone.Name),
            "Rules" => index >= 0 ? L["rule {0}", index + 1].Value : null,
            "Homes" => At(plan.Homes, home => home.Name),
            "Incomes" => At(plan.Incomes, income => income.Name),
            "OtherExpenses" => At(plan.OtherExpenses, expense => expense.Name),
            "Rent" => plan.Rent?.Name ?? L["Rent"],
            "LivingCosts" => plan.LivingCosts?.Name ?? L["Living costs"],
            "Withdrawals" => L["the withdrawals"],
            "You" => L["You"],
            "Partner" => L["Your fiscal partner"],
            "Cash" => L["Cash"],
            "Scenarios" => L["Futures"],
            "Inflation" => L["Prices"],
            "NetIncomeFromTaxation" => L["Net salary"],
            "TaxRules" => L["Tax rules (Settings)"],
            "StartYear" => L["Start year (Settings)"],
            _ => L["The basics"],
        };
        var mortgage = MortgagePattern().Match(path);
        if (mortgage.Success)
        {
            var homeIndex = int.Parse(mortgage.Groups["mortgage"].Value, CultureInfo.InvariantCulture);
            var home = list == "Homes" && index >= 0 && index < plan.Homes.Count ? plan.Homes[index]
                : list == "Milestones" && index >= 0 && index < plan.Milestones.Count && plan.Milestones[index] is PurchaseSetting purchase ? purchase.Home
                : null;
            if (home is not null && homeIndex < home.Mortgages.Count)
            {
                return home.Mortgages[homeIndex].Name;
            }
        }

        return item ?? path;
    }

    [GeneratedRegex(@"^(?<list>[A-Za-z]+)(\[(?<index>\d+)\])?")]
    private static partial Regex ItemPattern();

    [GeneratedRegex(@"Mortgages\[(?<mortgage>\d+)\]")]
    private static partial Regex MortgagePattern();

    /// <summary>A unique name for a new item: the name, or the name and a number.</summary>
    public string NewName(string name)
    {
        var used = plan.Accounts.Select(account => account.Name)
            .Concat(plan.Milestones.Select(milestone => milestone.Name))
            .Concat(plan.Homes.Select(home => home.Name))
            .ToHashSet();
        var candidate = name;
        for (var number = 2; used.Contains(candidate); number++)
        {
            candidate = $"{name} {number}";
        }

        return candidate;
    }

    internal static string Html(string text) => Encode(text);
}
