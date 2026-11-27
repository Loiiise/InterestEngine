namespace InterestEngine.Web.Components.Results;

/// <summary>
/// What a chart draws, one value per point on the x axis: bands (a low and a high edge), lines, stacked bars and
/// markers, and what the tooltip says at a point. Colors are the theme's tokens, such as <c>var(--chart-accent)</c>, so
/// a chart follows light and dark without being drawn again.
/// </summary>
public sealed class ChartSpec
{
    /// <summary>The label of every point.</summary>
    public required IReadOnlyList<string> X { get; init; }

    /// <summary>Areas between a low and a high edge, such as a likely range; drawn first, in order.</summary>
    public IReadOnlyList<ChartBand> Bands { get; init; } = [];

    /// <summary>Lines, drawn over the bands and bars, in order.</summary>
    public IReadOnlyList<ChartLine> Lines { get; init; } = [];

    /// <summary>Stacked bars, one bar per point: values above zero stack up, values below zero stack down.</summary>
    public IReadOnlyList<ChartStack> Stacks { get; init; } = [];

    /// <summary>Points to mark with a dashed line and a label, such as the month a home is bought.</summary>
    public IReadOnlyList<ChartMarker> Markers { get; init; } = [];

    /// <summary>The heading of the tooltip at a point.</summary>
    public required Func<int, string> TipTitle { get; init; }

    /// <summary>The rows of the tooltip at a point.</summary>
    public required Func<int, IReadOnlyList<TipRow>> Tip { get; init; }

    /// <summary>Every how many points the x axis is labelled, such as 12 for months labelled at year ends; worked out when unset.</summary>
    public int? XEvery { get; init; }

    /// <summary>How the y axis writes a value.</summary>
    public required Func<decimal, string> Axis { get; init; }
}

/// <summary>An area between a low and a high edge.</summary>
public sealed record ChartBand(IReadOnlyList<decimal> Low, IReadOnlyList<decimal> High, string Color, string Opacity);

/// <summary>A line; a missing value breaks it.</summary>
public sealed record ChartLine(IReadOnlyList<decimal?> Values, string Color, double Width = 2);

/// <summary>One series of stacked bars.</summary>
public sealed record ChartStack(IReadOnlyList<decimal> Values, string Color);

/// <summary>A marked point.</summary>
public sealed record ChartMarker(int Index, string Label);

/// <summary>One row of a tooltip: a color key, the value and what it is.</summary>
public sealed record TipRow(string Color, string Value, string Label, bool Area = false);

/// <summary>One entry of a legend.</summary>
public sealed record LegendItem(string Label, string? Color = null, string? Opacity = null, bool Line = false);
