using System.Globalization;
using InterestEngine.Runner;
using InterestEngine.Web.Formatting;
using InterestEngine.Web.Localization;
using InterestEngine.Web.Pages.Taxes;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Pages.Engines;

/// <summary>The pieces of the summary lines under "Advanced settings", which the pages share.</summary>
public static class Summaries
{
    /// <summary>"prices rise 1–3%", or a fixed rise.</summary>
    public static string Prices(IStringLocalizer<UiText> L, RateSetting inflation) => inflation.IsFixed
        ? L["prices rise {0}", Formats.Percent(inflation.Minimum)]
        : L["prices rise {0}–{1}", Formats.Percent(inflation.Minimum, 1).TrimEnd('%'), Formats.Percent(inflation.Maximum)];

    /// <summary>"what you add rises with prices", and the like.</summary>
    public static string Growth(IStringLocalizer<UiText> L, GrowthSetting growth, string what) => growth.Kind switch
    {
        GrowthKind.Stays => L["{0} stays the same", what],
        GrowthKind.FollowsInflation => L["{0} rises with prices", what],
        _ => L["{0} rises by {1} a year", what, Formats.Percent(growth.AnnualIncrease)],
    };

    /// <summary>"1,000 random futures", "no random futures", or "one outcome" with fixed rates.</summary>
    public static string Futures(IStringLocalizer<UiText> L, IEngineSettings settings) =>
        !settings.HasRanges() ? L["one outcome"]
        : settings.Scenarios.IncludeRandomRuns ? L["{0} random futures", Formats.Number(settings.Scenarios.Runs)]
        : L["no random futures"];

    /// <summary>
    /// The line under a page's essentials that names what it takes from the Settings page: "prices rise 1–3% · taxes:
    /// Netherlands, newest (2026) · from 2026 · no random futures". The taxes show only when the page is taxed.
    /// </summary>
    public static string Shared(IStringLocalizer<UiText> L, GeneralSettings general, IEngineSettings settings)
    {
        var parts = new List<string> { Prices(L, settings.Inflation) };
        if (settings.IsTaxed())
        {
            parts.Add(L["taxes: {0}", TaxText.Choice(L, general.TaxChoice, general.TaxRulesChanged)]);
        }

        parts.Add(L["from {0}", settings.StartYear.ToString(CultureInfo.InvariantCulture)]);
        parts.Add(Futures(L, settings));
        return string.Join(" · ", parts);
    }
}
