using InterestEngine.Core;
using InterestEngine.Runner;
using InterestEngine.Web.Localization;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Formatting;

/// <summary>
/// Turns a <see cref="SettingsIssue"/> into a message in the visitor's language. The Runner names the setting and the
/// rule only, so the messages live here, next to the other texts.
/// </summary>
public static class IssueText
{
    /// <summary>The message of an issue, with its limit written the way the field writes its value.</summary>
    public static string Message(IStringLocalizer<UiText> L, SettingsIssue issue, FieldUnit unit, Currency currency = Currency.EUR)
    {
        var limit = issue.Limit is { } value ? Limit(L, value, unit, currency) : "";
        return issue.Kind switch
        {
            IssueKind.MustBeAtLeast => L["At least {0}.", limit],
            IssueKind.MustBeAtMost => L["At most {0}.", limit],
            IssueKind.MustBeAbove => L["More than {0}.", limit],
            IssueKind.TooFewRunsForBands => L["At least {0}, so that at least ten futures fall outside the wide range on each side.", limit],
            IssueKind.MaximumBelowMinimum => L["The highest is below the lowest."],
            IssueKind.MustBeWholeYears => L["Whole years only, for a loan paid once a year."],
            IssueKind.Required => L["Fill this in."],
            IssueKind.PartsExceedAmount => L["The loan parts borrow more than the whole amount."],
            IssueKind.YearsReversed => L["The first year comes after the last."],
            IssueKind.NotDefined => L["Pick one of the choices."],
            IssueKind.Duplicate => L["This is used twice."],
            IssueKind.UnknownReference => L["Pick one from the list."],
            IssueKind.NotEarlier => L["Pick a milestone that comes before this one."],
            IssueKind.RequiresTaxes => L["This needs the taxes switched on."],
            IssueKind.RequiresDeductionLimit => L["This needs tax rules with a limit on pension deductions (jaarruimte)."],
            IssueKind.RequiresPartner => L["This needs a fiscal partner."],
            IssueKind.TooManyOwnHomes => L["You can live in one home at a time: a home can't be sold yet."],
            IssueKind.OneMortgageBorrowsTheRest => L["Exactly one mortgage should borrow the rest of the price."],
            IssueKind.RequiresAmountOrTarget => L["Set an amount or a target, or it would take everything those pots hold."],
            IssueKind.PaysFromItself => L["It can't take from the pot it saves into."],
            IssueKind.MustFollowInflation => L["With a target, this rises with prices."],
            IssueKind.MustStartAtZero => L["The first bracket starts at 0."],
            IssueKind.MustRise => L["Each bracket starts above the one before it."],
            IssueKind.Overlaps => L["This applies in a year another rule of the same kind does too."],
            IssueKind.NotUsedByBase => L["What this tax taxes doesn't use this."],
            IssueKind.RulesDisagree => L["A plan can't tax this beside another rule of the same years: where debts count, the rules may only differ in their deemed return, and only one tax may carry losses forward."],
            _ => L["Check this setting."],
        };
    }

    private static string Limit(IStringLocalizer<UiText> L, decimal value, FieldUnit unit, Currency currency) => unit switch
    {
        FieldUnit.Money => Formats.Money(value, currency),
        FieldUnit.Percent => Formats.Percent(value, 2),
        FieldUnit.Year => value.ToString("0", System.Globalization.CultureInfo.CurrentCulture),
        FieldUnit.Years => L["{0} years", Formats.Number(value)],
        FieldUnit.Months => L["{0} months", Formats.Number(value)],
        _ => Formats.Number(value),
    };
}
