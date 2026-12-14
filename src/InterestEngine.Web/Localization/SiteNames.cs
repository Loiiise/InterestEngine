using System.Globalization;
using InterestEngine.Runner;
using InterestEngine.Web.Pages.Taxes;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Localization;

/// <summary>
/// The names the site gives what it makes, in the visitor's language: an engine after its page, a new inflation setting,
/// and a tax setting after its figures, such as Mortgage 2, Dutch history and Germany 2025. A name stays as it was made:
/// switching languages renames nothing.
/// </summary>
public static class SiteNames
{
    /// <summary>The names in the language the site runs in.</summary>
    public static SettingsNames Of(IStringLocalizer<UiText> L) => new(
        kind => Engine(L, kind),
        L["Dutch history"],
        choice => choice.Kind switch
        {
            TaxChoiceKind.Country when choice.Year is { } year =>
                L["{0} {1}", TaxText.Country(L, choice.Country), year.ToString(CultureInfo.InvariantCulture)],
            TaxChoiceKind.Country => L["{0} (newest)", TaxText.Country(L, choice.Country)],
            _ => L["Blank rules"],
        });

    /// <summary>The name of a kind of engine: its page's name.</summary>
    public static string Engine(IStringLocalizer<UiText> L, EngineKind kind) => kind switch
    {
        EngineKind.CompoundInterest => L["Compound interest"],
        EngineKind.Mortgage => L["Mortgage"],
        EngineKind.Pension => L["Pension"],
        EngineKind.Loan => L["Loan"],
        _ => L["Plan"],
    };
}
