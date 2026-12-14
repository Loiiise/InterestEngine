using System.Globalization;
using InterestEngine.Runner;
using InterestEngine.Web.Formatting;
using InterestEngine.Web.Localization;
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

    /// <summary>A range in a few characters, "0.2–4.4%", or a fixed rate, "2%".</summary>
    public static string Range(RateSetting rate) => rate.IsFixed
        ? Formats.Percent(rate.Minimum)
        : $"{Formats.Percent(rate.Minimum, 1).TrimEnd('%')}–{Formats.Percent(rate.Maximum)}";

    /// <summary>
    /// What an engine takes from the Settings page, in pieces for the line under a page's essentials: the inflation setting
    /// and, when the engine is taxed, the tax setting, by name; then "from 2026" and its random futures.
    /// </summary>
    public static (string? Prices, string? Taxes, string Others) Shared(IStringLocalizer<UiText> L, IEngineSettings settings) =>
    (
        settings.InflationSetting,
        settings.IsTaxed() ? (settings as ITaxedSettings)?.TaxSetting : null,
        $"{L["from {0}", settings.StartYear.ToString(CultureInfo.InvariantCulture)]} · {Futures(L, settings)}"
    );
}
