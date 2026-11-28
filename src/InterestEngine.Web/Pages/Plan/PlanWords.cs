using System.Text;
using InterestEngine.Loan;
using InterestEngine.Runner;
using InterestEngine.Web.Formatting;
using InterestEngine.Web.Localization;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Pages.Plan;

/// <summary>
/// The plan written out in sentences, from the settings, so you can check it says what you meant: values in bold,
/// references to items in the accent color.
/// </summary>
public static class PlanWords
{
    /// <summary>The plan in words, as markup.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="L">The texts.</param>
    /// <param name="taxes">Where the tax rules come from, in a few words, such as "Netherlands, newest (2026)".</param>
    public static string Of(PlanSettings plan, IStringLocalizer<UiText> L, string taxes)
    {
        var text = new PlanText(plan, L);
        string B(object value) => $"<b>{PlanText.Html(value.ToString() ?? "")}</b>";
        string I(string name) => $"<i>{PlanText.Html(name)}</i>";
        string Money(decimal amount) => Formats.Money(amount, plan.Currency);
        var html = new StringBuilder();

        // Where it starts, and the money that comes in and goes out.
        var opening = new StringBuilder(L["You start in {0} with {1} in cash, for {2}.", B(plan.StartYear), B(Money(plan.StartingCash)), B(L["{0} years", plan.Years].Value)]);
        var incomes = plan.Incomes.Select(income => income.Name).ToList();
        if (plan.NetIncomeFromTaxation && plan.Taxed)
        {
            incomes.Insert(0, L["your net salary"]);
        }

        if (incomes.Count > 0)
        {
            var names = And(L, incomes.Select(name => B(name)).ToList());
            opening.Append(' ').Append(incomes.Count == 1 ? L["Every month {0} comes in.", names] : L["Every month {0} come in.", names]);
        }

        var spending = new List<string>();
        if (plan.Rent is { } rent)
        {
            spending.Add(L["{0} rent until you own a home", B(Money(rent.MonthlyAmount))]);
        }

        if (plan.LivingCosts is { } living)
        {
            spending.Add(L["{0} living costs", B(Money(living.MonthlyAmount))]);
        }

        spending.AddRange(plan.OtherExpenses.Select(expense => L["{0} for {1}", B(Money(expense.MonthlyAmount)), I(expense.Name)].Value));
        if (spending.Count > 0)
        {
            opening.Append(' ').Append(L["You pay {0}.", And(L, spending)]);
        }

        html.Append("<p>").Append(opening).Append("</p>");

        // What pays itself.
        var commitments = new List<string>();
        foreach (var account in plan.Accounts)
        {
            switch (account)
            {
                case LoanAccountSetting loan when loan.RepaymentType == LoanRepaymentType.FixedPayment:
                    commitments.Add(L["{0} ({1}) is paid off by {2} a month.", I(loan.Name), Money(loan.Principal), Money(loan.Payment ?? 0m)]);
                    break;
                case LoanAccountSetting loan:
                    commitments.Add(L["{0} ({1}) is paid off in {2} months.", I(loan.Name), Money(loan.Principal), loan.TermInMonths]);
                    break;
                case DebtSetting debt:
                    commitments.Add(L["{0} ({1}) is repaid by {2} a month.", I(debt.Name), Money(debt.Owed), Money(debt.MonthlyRepayment)]);
                    break;
            }
        }

        foreach (var home in plan.Homes)
        {
            commitments.Add(L["You own {0}, worth {1}.", I(home.Name), Money(home.Value)]);
        }

        if (commitments.Count > 0)
        {
            html.Append("<p>").Append(string.Join(' ', commitments)).Append("</p>");
        }

        // The choices, in order.
        if (plan.Rules.Count > 0)
        {
            html.Append("<ol>");
            foreach (var rule in plan.Rules)
            {
                var window = text.Window(rule.From, rule.Until);
                var when = window == L["always"] ? "" : $" ({PlanText.Html(window)})";
                html.Append("<li>").Append(rule switch
                {
                    SaveSetting save when save.Share == 1m && save.MonthlyAmount is null => L["Everything above the reserve goes to {0}{1}.", I(text.NameOf(save.AccountId)), when],
                    SaveSetting save => L["Part of what's above the reserve goes to {0}{1}.", I(text.NameOf(save.AccountId)), when],
                    ContributeSetting { YearlyAmount: null } contribution => L["As much as you may goes into {0} every January{1}.", I(text.NameOf(contribution.PensionId)), when],
                    ContributeSetting contribution => L["{0} goes into {1} every January{2}.", B(Money(contribution.YearlyAmount ?? 0m)), I(text.NameOf(contribution.PensionId)), when],
                    _ => "",
                }).Append("</li>");
            }

            html.Append("</ol>");
        }

        // The milestones, in order.
        foreach (var milestone in plan.Milestones)
        {
            switch (milestone)
            {
                case GoalSetting goal:
                    html.Append("<p>").Append(goal.AccountIds.Count == 1
                        ? L["Once {0} holds {1}, that's {2}.", I(text.Names(goal.AccountIds)), B(Money(goal.Amount)), I(goal.Name)]
                        : L["Once {0} hold {1}, that's {2}.", I(text.Names(goal.AccountIds)), B(Money(goal.Amount)), I(goal.Name)]).Append("</p>");
                    break;
                case PurchaseSetting purchase:
                    var buy = purchase.NotBefore.Kind == MomentKind.Milestone ? L["After {0}, you buy", I(text.Moment(purchase.NotBefore))].Value : L["You buy"].Value;
                    html.Append("<p>").Append(L["{0} {1} for {2}: {3} down and {4} costs from {5}.", buy, I(purchase.Home.Name), Money(purchase.Home.Value),
                        Formats.Percent(purchase.DownPaymentShare), Formats.Percent(purchase.CostsShare), I(text.Names(purchase.PaidFromIds))]).Append("</p>");
                    break;
            }
        }

        // Shortfalls and taxes.
        var closing = new StringBuilder();
        if (plan.Withdrawals.Count > 0)
        {
            closing.Append(plan.Withdrawals.Count == 1
                ? L["Short on cash? It comes from {0}.", I(text.NameOf(plan.Withdrawals[0]))]
                : L["Short on cash? {0}, in that order.", string.Join(", ", plan.Withdrawals.Select(id => I(text.NameOf(id))))]).Append(' ');
        }

        closing.Append(!plan.Taxed ? L["No taxes."] : plan.Partner is null ? L["Taxes: {0}, one taxpayer.", taxes] : L["Taxes: {0}, two fiscal partners.", taxes]);
        html.Append("<p>").Append(closing).Append("</p>");
        return html.ToString();
    }

    /// <summary>A list in words: "a", "a and b", "a, b and c".</summary>
    private static string And(IStringLocalizer<UiText> L, IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        _ => L["{0} and {1}", string.Join(", ", items.Take(items.Count - 1)), items[^1]],
    };
}
