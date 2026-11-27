using InterestEngine.Web.Components.Results;
using InterestEngine.Web.Localization;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Pages.Engines;

/// <summary>
/// How the pages draw and word a spread, the same everywhere: across the futures it is "most likely" in a likely and a
/// wide range; without them it is "expected", between the worst and the best case.
/// </summary>
public static class SpreadText
{
    /// <summary>What the value a spread leads with is: "most likely", "expected", or, for one outcome, the figure's name.</summary>
    public static string Mid(IStringLocalizer<UiText> L, SpreadKind kind, string name) => kind switch
    {
        SpreadKind.Futures => L["Most likely"].ToLowerFirst(),
        SpreadKind.Cases => L["Expected"].ToLowerFirst(),
        _ => name,
    };

    /// <summary>The hint under a tile: "most likely · 8 in 10 futures: a – b", "expected · worst to best case: a – b", or the text for one outcome.</summary>
    public static string Hint(IStringLocalizer<UiText> L, SpreadKind kind, Spread spread, Func<decimal, string> format, string single) => kind switch
    {
        SpreadKind.Futures => L["most likely · 8 in 10 futures: {0} – {1}", format(spread.Low), format(spread.High)],
        SpreadKind.Cases => L["expected · worst to best case: {0} – {1}", format(spread.Low), format(spread.High)],
        _ => single,
    };

    /// <summary>The bands a chart draws behind a figure: the wide and the likely range, or the worst to the best case.</summary>
    public static IReadOnlyList<ChartBand> Bands(SpreadKind kind, IReadOnlyList<Spread> spreads, string color) => kind switch
    {
        SpreadKind.Futures =>
        [
            new ChartBand([.. spreads.Select(spread => spread.Low)], [.. spreads.Select(spread => spread.High)], color, "var(--band-outer)"),
            new ChartBand([.. spreads.Select(spread => spread.LikelyLow ?? spread.Mid)], [.. spreads.Select(spread => spread.LikelyHigh ?? spread.Mid)], color, "var(--band-inner)"),
        ],
        SpreadKind.Cases => [new ChartBand([.. spreads.Select(spread => spread.Low)], [.. spreads.Select(spread => spread.High)], color, "var(--band-cases)")],
        _ => [],
    };

    /// <summary>The line through the values the spreads lead with.</summary>
    public static ChartLine Line(IReadOnlyList<Spread> spreads, string color, double width = 2.4) =>
        new([.. spreads.Select(spread => (decimal?)spread.Mid)], color, width);

    /// <summary>The tooltip rows of a spread's ranges, after the row of its value.</summary>
    public static IEnumerable<TipRow> RangeRows(IStringLocalizer<UiText> L, SpreadKind kind, Spread spread, string color, Func<decimal, string> format) => kind switch
    {
        SpreadKind.Futures =>
        [
            new TipRow(color, $"{format(spread.LikelyLow ?? spread.Mid)} – {format(spread.LikelyHigh ?? spread.Mid)}", L["Likely range"].ToLowerFirst(), true),
            new TipRow(color, $"{format(spread.Low)} – {format(spread.High)}", L["wide range"], true),
        ],
        SpreadKind.Cases => [new TipRow(color, $"{format(spread.Low)} – {format(spread.High)}", L["Worst to best case"].ToLowerFirst(), true)],
        _ => [],
    };

    /// <summary>The legend entries of the bands.</summary>
    public static IEnumerable<LegendItem> Legend(IStringLocalizer<UiText> L, SpreadKind kind, string color) => kind switch
    {
        SpreadKind.Futures => [new LegendItem(L["Likely range: half of the futures"], color, ".42"), new LegendItem(L["Wide range: 8 in 10 futures"], color, ".18")],
        SpreadKind.Cases => [new LegendItem(L["Worst to best case: the worst or best rates every year"], color, ".28")],
        _ => [],
    };
}
