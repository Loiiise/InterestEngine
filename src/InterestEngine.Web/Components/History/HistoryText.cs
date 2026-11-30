using System.Globalization;
using InterestEngine.Core;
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
    /// The years the default movement comes from: the first and the last year of the euro countries' interest rates, as
    /// <see cref="RateHistory.Movement(int?, int?)"/> pools them.
    /// </summary>
    private static readonly Lazy<(int From, int To)> MovementYears = new(() =>
    {
        var series = (
            from country in RateHistory.Countries
            where country != Country.EuropeanUnion
            from kind in RateHistory.Kinds(country)
            where kind != RateKind.Inflation
            select RateHistory.Series(country, kind)).ToList();
        return (series.Min(item => item.FirstYear), series.Max(item => item.LastYear));
    });

    /// <summary>
    /// A country's name as a sentence has it, or "the euro area" for <see cref="Country.EuropeanUnion"/>, whose history
    /// is the euro area as a whole rather than the Union's staff.
    /// </summary>
    public static string Area(IStringLocalizer<UiText> L, Country country) => country switch
    {
        Country.EuropeanUnion => L["the euro area"],
        Country.Netherlands => L["the Netherlands"],
        _ => TaxText.Country(L, country),
    };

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
    /// Where the shared inflation's default comes from: what the history of every year suggests for the country a new
    /// <see cref="HistoryChoice"/> starts with, the Netherlands.
    /// </summary>
    public static string DefaultInflation(IStringLocalizer<UiText> L) =>
        RateSuggestions.Inflation(new HistoryChoice()) is { } suggestion
            ? L["The default range comes from prices in {0}, {1}–{2}.",
                Area(L, suggestion.Country),
                suggestion.FromYear.ToString(CultureInfo.InvariantCulture), suggestion.ToYear.ToString(CultureInfo.InvariantCulture)]
            : "";

    /// <summary>
    /// Where <see cref="RateMovement.Default"/> comes from: how every interest rate of every euro country moved with its
    /// prices, over the years they have figures for.
    /// </summary>
    public static string DefaultMovement(IStringLocalizer<UiText> L) =>
        L["Based on how interest rates moved with prices in the euro countries, {0}–{1}: interest followed prices a little (moving together {2}) and rates kept part of where they were for a year or two (staying put {3}).",
            MovementYears.Value.From.ToString(CultureInfo.InvariantCulture), MovementYears.Value.To.ToString(CultureInfo.InvariantCulture),
            Formats.Number(RateMovement.Default.Correlation, 2), Formats.Number(RateMovement.Default.Persistence, 2)];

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
