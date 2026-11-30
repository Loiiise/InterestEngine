using System.Globalization;
using InterestEngine.Data;
using InterestEngine.Data.Rates;
using InterestEngine.Runner;
using InterestEngine.Web.Formatting;
using InterestEngine.Web.Localization;
using InterestEngine.Web.Pages.Taxes;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Components.History;

/// <summary>The words for the rate history: where its figures are from, what they are, and the line a suggestion makes.</summary>
public static class HistoryText
{
    /// <summary>
    /// A country's name, or "the euro area" for <see cref="Country.EuropeanUnion"/>, whose history is the euro area as a
    /// whole rather than the Union's staff.
    /// </summary>
    public static string Area(IStringLocalizer<UiText> L, Country country) =>
        country == Country.EuropeanUnion ? L["the euro area"] : TaxText.Country(L, country);

    /// <summary>The same as a name of its own, for a list or the start of a sentence.</summary>
    public static string AreaName(IStringLocalizer<UiText> L, Country country) =>
        country == Country.EuropeanUnion ? L["The euro area as a whole"] : TaxText.Country(L, country);

    /// <summary>What a kind of rate is, as a line starts with it.</summary>
    public static string Kind(IStringLocalizer<UiText> L, RateKind kind) => kind switch
    {
        RateKind.Inflation => L["Prices"],
        RateKind.Savings => L["Savings accounts"],
        RateKind.MortgageVariable => L["Variable mortgages"],
        RateKind.MortgageFixed1To5Years => L["Mortgages fixed for 1–5 years"],
        RateKind.MortgageFixed5To10Years => L["Mortgages fixed for 5–10 years"],
        RateKind.MortgageFixedOver10Years => L["Mortgages fixed for over 10 years"],
        RateKind.ConsumerCredit => L["Consumer credit"],
        _ => kind.ToString(),
    };

    /// <summary>
    /// The line of a suggestion: what history says and where from, saying when the euro area stands in for the chosen
    /// country.
    /// </summary>
    public static string Line(IStringLocalizer<UiText> L, RateSuggestion suggestion, Country chosen)
    {
        var line = L["{0} in {1}, {2}–{3}: between {4} and {5} a year, {6} on average.",
            Kind(L, suggestion.Kind), Area(L, suggestion.Country),
            suggestion.FromYear.ToString(CultureInfo.InvariantCulture), suggestion.ToYear.ToString(CultureInfo.InvariantCulture),
            Formats.Percent(suggestion.Minimum), Formats.Percent(suggestion.Maximum), Formats.Percent(suggestion.Average)];
        return suggestion.Country == chosen
            ? line
            : L["{0} has too few years of these figures. {1}", AreaName(L, chosen), line];
    }
}
