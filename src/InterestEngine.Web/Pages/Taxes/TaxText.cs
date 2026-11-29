using System.Globalization;
using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;
using InterestEngine.Runner;
using InterestEngine.Tax;
using InterestEngine.Web.Formatting;
using InterestEngine.Web.Localization;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Pages.Taxes;

/// <summary>The words for tax rules: country names, where the rules come from, and a summary line of every kind of rule.</summary>
public static class TaxText
{
    /// <summary>A country's name in the visitor's language.</summary>
    public static string Country(IStringLocalizer<UiText> L, Country country) => country switch
    {
        Data.Country.Austria => L["Austria"],
        Data.Country.Belgium => L["Belgium"],
        Data.Country.Bulgaria => L["Bulgaria"],
        Data.Country.Croatia => L["Croatia"],
        Data.Country.Cyprus => L["Cyprus"],
        Data.Country.Estonia => L["Estonia"],
        Data.Country.Finland => L["Finland"],
        Data.Country.France => L["France"],
        Data.Country.Germany => L["Germany"],
        Data.Country.Greece => L["Greece"],
        Data.Country.Ireland => L["Ireland"],
        Data.Country.Italy => L["Italy"],
        Data.Country.Latvia => L["Latvia"],
        Data.Country.Lithuania => L["Lithuania"],
        Data.Country.Luxembourg => L["Luxembourg"],
        Data.Country.Malta => L["Malta"],
        Data.Country.Netherlands => L["Netherlands"],
        Data.Country.Portugal => L["Portugal"],
        Data.Country.Slovakia => L["Slovakia"],
        Data.Country.Slovenia => L["Slovenia"],
        Data.Country.Spain => L["Spain"],
        Data.Country.EuropeanUnion => L["European Union institutions"],
        _ => country.ToString(),
    };

    /// <summary>The newest year a country has figures of, if it has any.</summary>
    public static int? NewestYear(Country country) =>
        Enum.IsDefined(country) && TaxSystemPresets.Years(country) is { Count: > 0 } years ? years[^1] : null;

    /// <summary>
    /// Where the rules come from, in a few words: "Netherlands, 2026", "Netherlands, newest (2026)", "“Lower box 3”" or
    /// "blank rules", with "changed" when they were.
    /// </summary>
    public static string Choice(IStringLocalizer<UiText> L, TaxChoice choice, bool changed)
    {
        string text = choice.Kind switch
        {
            TaxChoiceKind.Country when choice.Year is { } year => L["{0}, {1}", Country(L, choice.Country), year.ToString(CultureInfo.InvariantCulture)],
            TaxChoiceKind.Country when NewestYear(choice.Country) is { } newest => L["{0}, newest ({1})", Country(L, choice.Country), newest.ToString(CultureInfo.InvariantCulture)],
            TaxChoiceKind.Country => Country(L, choice.Country),
            TaxChoiceKind.Own => L["“{0}”", choice.Name ?? ""],
            _ => L["blank rules"],
        };
        return changed ? L["{0}, changed", text] : text;
    }

    /// <summary>"from 2027", "until 2028", "2027 to 2028" or "every year".</summary>
    public static string Years(IStringLocalizer<UiText> L, int? from, int? until) => (from, until) switch
    {
        (null, null) => L["every year"],
        ({ } first, null) => L["from {0}", first.ToString(CultureInfo.InvariantCulture)],
        (null, { } last) => L["until {0}", last.ToString(CultureInfo.InvariantCulture)],
        ({ } first, { } last) when first == last => first.ToString(CultureInfo.InvariantCulture),
        ({ } first, { } last) => L["{0} to {1}", first.ToString(CultureInfo.InvariantCulture), last.ToString(CultureInfo.InvariantCulture)],
    };

    /// <summary>"35.75 % to 49.50 %", "36 %", or "nothing" for brackets.</summary>
    public static string Rates(IStringLocalizer<UiText> L, List<BracketData>? brackets)
    {
        var rates = brackets?.Where(bracket => bracket is not null).Select(bracket => bracket.Rate).ToList() ?? [];
        return rates.Count switch
        {
            0 => L["nothing"],
            _ when rates.Min() == rates.Max() => Formats.Percent(rates[0], 2),
            _ => L["{0} to {1}", Formats.Percent(rates.Min(), 2), Formats.Percent(rates.Max(), 2)],
        };
    }

    /// <summary>The summary of the income tax rules: their brackets, credits, contributions and deductions.</summary>
    public static string IncomeTax(IStringLocalizer<UiText> L, List<IncomeTaxData>? rules)
    {
        if (rules is not { Count: > 0 } || rules[0] is not { } first)
        {
            return L["none"];
        }

        var brackets = first.Brackets?.Count ?? 0;
        var parts = new List<string>
        {
            brackets == 1 ? L["1 bracket, {0}", Rates(L, first.Brackets)] : L["{0} brackets, {1}", brackets, Rates(L, first.Brackets)],
        };
        if (first.Credits is { Count: > 0 } credits)
        {
            parts.Add(credits.Count == 1 ? L["1 credit"] : L["{0} credits", credits.Count]);
        }

        if (first.Contributions is { Count: > 0 } contributions)
        {
            parts.Add(contributions.Count == 1 ? L["1 contribution"] : L["{0} contributions", contributions.Count]);
        }

        if (first.IncomeDeductions is { Count: > 0 } deductions)
        {
            parts.Add(deductions.Count == 1 ? L["1 deduction"] : L["{0} deductions", deductions.Count]);
        }

        if (rules.Count > 1)
        {
            parts.Add(L["{0} rules over time", rules.Count]);
        }

        return string.Join(" · ", parts);
    }

    /// <summary>The summary of the own-home rules.</summary>
    public static string OwnHome(IStringLocalizer<UiText> L, List<OwnHomeData>? rules)
    {
        if (rules is not { Count: > 0 } || rules[0] is not { } first)
        {
            return L["none: the home plays no part"];
        }

        var parts = new List<string> { L["imputed rent {0}", Rates(L, first.ImputedRent)] };
        if (first.ExcessImputedRentDeduction > 0m)
        {
            parts.Add(L["Wet Hillen {0}", Formats.Percent(first.ExcessImputedRentDeduction, 3)]);
        }

        if (first.MaximumDeductionRate is { } maximum)
        {
            parts.Add(L["deductions save at most {0}", Formats.Percent(maximum, 2)]);
        }

        if (rules.Count > 1)
        {
            parts.Add(L["{0} rules over time", rules.Count]);
        }

        return string.Join(" · ", parts);
    }

    /// <summary>The summary of the taxes on capital of every asset class.</summary>
    public static string Capital(IStringLocalizer<UiText> L, TaxSystemData rules)
    {
        var count = (rules.Savings?.Count ?? 0) + (rules.Investments?.Count ?? 0) + (rules.RealEstate?.Count ?? 0);
        if (count == 0)
        {
            return L["none"];
        }

        var bases = new[] { rules.Savings, rules.Investments, rules.RealEstate }
            .SelectMany(list => list ?? [])
            .Where(rule => rule is not null)
            .Select(rule => (rule.FromYear, Base: Base(L, rule.Base).ToLowerFirst()))
            .Distinct()
            .OrderBy(rule => rule.FromYear ?? int.MinValue)
            .Select(rule => rule.FromYear is { } year ? L["from {0} {1}", year.ToString(CultureInfo.InvariantCulture), rule.Base].Value : rule.Base);
        return string.Join(", ", bases.Distinct());
    }

    /// <summary>The summary of the rules on debts.</summary>
    public static string Debts(IStringLocalizer<UiText> L, List<DebtDeductionData>? rules) =>
        rules is not { Count: > 0 }
            ? L["debts don't count"]
            : string.Join(", ", rules.Where(rule => rule is not null).Select(rule =>
                rule.Threshold == 0m && rule.DeemedReturn == 0m
                    ? L["{0}: their interest lowers the return", Years(L, rule.FromYear, rule.UntilYear)].Value
                    : L["{0}: above {1}, at {2}", Years(L, rule.FromYear, rule.UntilYear), Formats.Money(rule.Threshold), Formats.Percent(rule.DeemedReturn, 2)].Value));

    /// <summary>The summary of the pension deduction limit.</summary>
    public static string Limit(IStringLocalizer<UiText> L, PensionDeductionData? limit) => limit switch
    {
        null => L["every contribution is deductible"],
        { Rate: 0m, Amount: 0m } => L["nothing is deductible"],
        { Rate: 0m } => L["at most {0}", Formats.Money(limit.Amount)],
        _ => L["{0} of the income above {1}", Formats.Percent(limit.Rate, 2), Formats.Money(limit.Franchise)],
    };

    /// <summary>The summary of how the amounts grow.</summary>
    public static string Growth(IStringLocalizer<UiText> L, IndexationData? growth) => growth switch
    {
        null => L["nothing"],
        { AnnualIncrease: 0m, InflationLinkage: 1m } => L["with prices, every year"],
        { AnnualIncrease: 0m, InflationLinkage: 0m } => L["They stay the same"].ToLowerFirst(),
        _ => L["{0} a year, plus {1} of the rise in prices", Formats.Percent(growth.AnnualIncrease, 2), Formats.Percent(growth.InflationLinkage, 0)],
    };

    /// <summary>What a capital tax taxes.</summary>
    public static LocalizedString Base(IStringLocalizer<UiText> L, CapitalTaxBase taxBase) => taxBase switch
    {
        CapitalTaxBase.Wealth => L["Wealth"],
        CapitalTaxBase.DeemedReturn => L["A deemed return"],
        CapitalTaxBase.ActualReturn => L["The actual return"],
        CapitalTaxBase.RealizedGain => L["Realized gains"],
        _ => new LocalizedString(taxBase.ToString(), taxBase.ToString()),
    };
}
