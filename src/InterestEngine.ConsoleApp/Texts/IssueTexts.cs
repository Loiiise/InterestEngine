using System.Globalization;
using System.Text.RegularExpressions;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// A sentence per problem the Runner finds in the settings, naming the value in words and the flag that sets it: "The
/// years (--years) must be at least 1."
/// </summary>
internal static partial class IssueTexts
{
    /// <summary>What a field is in words, the flag that sets it, and how its limits are written.</summary>
    private sealed record FieldText(string Words, string Flag, Unit Unit = Unit.Number);

    private enum Unit
    {
        Number,
        Rate,
        Months,
        Amount,
    }

    /// <summary>What names a setting without a flag of its own, such as one of a plan's accounts.</summary>
    private const string Unnamed = "a setting";

    private static readonly Dictionary<string, FieldText> Fields = new(StringComparer.Ordinal)
    {
        ["StartingAmount"] = new("starting amount", "--starting-amount", Unit.Amount),
        ["Return"] = new("return", "--return", Unit.Rate),
        ["Years"] = new("years", "--years"),
        ["Contribution"] = new("contribution", "--contribution", Unit.Amount),
        ["Period"] = new("period", "--period"),
        ["ContributionGrowth"] = new("contribution's growth", "--contribution-growth", Unit.Rate),
        ["ContributionTiming"] = new("contribution's timing", "--contribution-timing"),
        ["RateConvention"] = new("rate convention", "--rate-convention"),
        ["AssetClass"] = new("asset class", "--asset-class"),
        ["TaxRules"] = new("tax rules", "--tax"),
        ["Amount"] = new("amount", "--amount", Unit.Amount),
        ["InterestRate"] = new("rate", "--rate", Unit.Rate),
        ["TermInMonths"] = new("term", "--term", Unit.Months),
        ["RepaymentType"] = new("repayment", "--repayment"),
        ["Payment"] = new("payment", "--payment", Unit.Amount),
        ["TermYears"] = new("term", "--term"),
        ["FixedRateMonths"] = new("fixed period", "--fixed-period", Unit.Months),
        ["InterestDeductionMonths"] = new("deduction period", "--deduction-period", Unit.Months),
        ["AdditionalParts"] = new("loan parts", "--part", Unit.Amount),
        ["FollowUpRate"] = new("follow-up rate", "--follow-up-rate", Unit.Rate),
        ["HomeValue"] = new("home value", "--home-value", Unit.Amount),
        ["HomeValueGrowth"] = new("home value's growth", "--home-value-growth", Unit.Rate),
        ["Income"] = new("income", "--income", Unit.Amount),
        ["OtherIncomes"] = new("other income", "--other-income", Unit.Amount),
        ["StatePensionYear"] = new("state pension year", "--state-pension-year"),
        ["AccumulationYears"] = new("saving years", "--saving-years"),
        ["PayoutYears"] = new("payout years", "--payout-years"),
        ["StartingCapital"] = new("starting capital", "--starting-capital", Unit.Amount),
        ["Salary"] = new("salary", "--salary", Unit.Amount),
        ["StatePension"] = new("state pension", "--state-pension", Unit.Amount),
        ["PensionAccrual"] = new("pension accrual", "--pension-accrual", Unit.Amount),
        ["AlternativeAssetClass"] = new("alternative's asset class", "--alternative-asset-class"),
        ["Inflation"] = new("inflation", "--inflation", Unit.Rate),
        ["StartYear"] = new("start year", "--start-year"),
        ["Currency"] = new("currency", "--currency"),
        ["Scenarios"] = new("random futures", "--runs"),
        ["Scenarios.Runs"] = new("number of random futures", "--runs"),
        ["Scenarios.Movement"] = new("movement", "--movement"),
        ["Scenarios.Correlation"] = new("correlation", "--correlation"),
        ["Scenarios.Persistence"] = new("persistence", "--persistence"),
        ["StartingCash"] = new("starting cash", "--starting-cash", Unit.Amount),
    };

    /// <summary>The sentence of a problem.</summary>
    /// <param name="issue">The issue.</param>
    /// <param name="placeOf">
    /// Where a settings file has the setting, given the setting and its flag; <see langword="null"/> when a flag gave it.
    /// </param>
    public static string Of(SettingsIssue issue, Func<string, string, string?>? placeOf = null)
    {
        var field = FieldOf(issue.Field);
        var place = placeOf?.Invoke(issue.Field, field.Flag);
        var name = place is null ? $"The {field.Words} ({field.Flag})"
            : field.Flag == Unnamed ? $"The setting {place}"
            : $"The {field.Words} ({place})";
        var limit = issue.Limit is { } value ? Limit(value, field.Unit, issue.Field) : "";
        return issue.Kind switch
        {
            IssueKind.MustBeAtLeast => $"{name} must be at least {limit}.",
            IssueKind.MustBeAtMost => $"{name} must be at most {limit}.",
            IssueKind.MustBeAbove => $"{name} must be above {limit}.",
            IssueKind.TooFewRunsForBands when issue.Limit is { } runs =>
                $"{name} must be at least {Words.Count((long)runs)}, so that ten futures lie beyond each edge of every band: " +
                $"write --runs {((long)runs).ToString(CultureInfo.InvariantCulture)} or more, or 0 for none.",
            IssueKind.MaximumBelowMinimum => $"{name} is a range from high to low: write it lowest first.",
            IssueKind.MustBeWholeYears => $"{name} must be whole years when it's paid yearly (--period year).",
            IssueKind.Required => $"{name} is needed.",
            IssueKind.PartsExceedAmount =>
                "The loan parts (--part) come to more than the whole mortgage (<amount>): the main part is what's left of " +
                "the amount after the parts.",
            IssueKind.YearsReversed => $"{name} has from= after until=: write the first year first.",
            IssueKind.NotDefined => $"{name} isn't one of the choices.",
            IssueKind.RequiresTaxes =>
                $"{name} needs taxes, which are off in the plan: name rules with --tax, like --tax nl, or run it on rules that " +
                "tax nothing with --tax none.",
            IssueKind.RequiresDeductionLimit =>
                $"{name} needs tax rules with a limit on pension deductions (jaarruimte): a contribution without an amount pays " +
                "the most that can be deducted. Give it an amount, or name rules that have one, like --tax nl.",
            _ => $"{name} can't be used: {Names.Kebab(issue.Kind.ToString()).Replace('-', ' ')}.",
        };
    }

    /// <summary>The words and flag of a field: <c>AdditionalParts[1].Principal</c> is the principal of the third part.</summary>
    private static FieldText FieldOf(string field)
    {
        if (Fields.TryGetValue(field, out var text))
        {
            return text;
        }

        var match = ItemPattern().Match(field);
        if (match.Success)
        {
            var list = match.Groups["list"].Value;
            var number = int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture) + 1;
            var member = match.Groups["member"].Value;
            if (list == "AdditionalParts")
            {
                // Part 1 is the main part, so the first --part is part 2, as in the parts file.
                var key = member switch
                {
                    ".Principal" => "principal=",
                    ".InterestRate" => "rate=",
                    ".TermYears" => "term=",
                    ".FixedRateMonths" => "fixed-period=",
                    ".InterestDeductionMonths" => "deduction-period=",
                    ".RepaymentType" => "repayment=",
                    _ => "",
                };
                var unit = member switch
                {
                    ".InterestRate" => Unit.Rate,
                    ".FixedRateMonths" or ".InterestDeductionMonths" => Unit.Months,
                    ".Principal" => Unit.Amount,
                    _ => Unit.Number,
                };
                return new FieldText($"{key} of loan part {number + 1}".TrimStart(), $"--part {Ordinal(number)}", unit);
            }

            if (list == "OtherIncomes")
            {
                return new FieldText($"{Member(member)} of other income {number}".TrimStart(), $"--other-income {Ordinal(number)}", UnitOf(member));
            }
        }

        var dot = field.IndexOf('.', StringComparison.Ordinal);
        if (dot > 0 && Fields.TryGetValue(field[..dot], out var parent))
        {
            var member = field[dot..];
            return new FieldText($"{parent.Words}{(member.Length > 1 ? $": {Member(member)}" : "")}", parent.Flag, UnitOf(member));
        }

        return new FieldText(Names.Kebab(field.Replace(".", "", StringComparison.Ordinal)).Replace('-', ' '), Unnamed);
    }

    private static string Member(string member) => member.TrimStart('.') switch
    {
        "Amount" => "amount",
        "FromYear" => "from",
        "UntilYear" => "until",
        "AnnualIncrease" => "yearly increase",
        "InflationLinkage" => "share of inflation",
        "Growth.AnnualIncrease" => "growth",
        "Growth.InflationLinkage" => "growth's share of inflation",
        var other => Names.Kebab(other.Replace(".", "", StringComparison.Ordinal)).Replace('-', ' '),
    };

    private static Unit UnitOf(string member) =>
        member.EndsWith("Amount", StringComparison.Ordinal) ? Unit.Amount
        : member.EndsWith("AnnualIncrease", StringComparison.Ordinal) ? Unit.Rate
        : Unit.Number;

    private static string Ordinal(int number) => number switch
    {
        1 => "(the first)",
        2 => "(the second)",
        3 => "(the third)",
        _ => $"(number {number.ToString(CultureInfo.InvariantCulture)})",
    };

    private static string Limit(decimal value, Unit unit, string field) => unit switch
    {
        Unit.Rate when !field.EndsWith("InflationLinkage", StringComparison.Ordinal) => Words.Percent(value),
        Unit.Months => Words.Duration((long)value),
        Unit.Amount => value == decimal.Truncate(value) ? Words.Count((long)value) : Words.Money(value),
        _ => value.ToString(CultureInfo.InvariantCulture),
    };

    [GeneratedRegex(@"^(?<list>[A-Za-z]+)\[(?<index>[0-9]+)\](?<member>(\.[A-Za-z.]+)?)$")]
    private static partial Regex ItemPattern();
}
