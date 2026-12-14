using System.Text;
using InterestEngine.Core;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>A value of the summary: one amount, the range between the scenarios, or the futures' percentiles.</summary>
internal abstract record SummaryValue
{
    /// <summary>The value turned over, for an amount shown without its sign: a range stays lowest first.</summary>
    public abstract SummaryValue Negated();

    /// <summary>The value the label goes by: the expected path's, or the most likely future's.</summary>
    public abstract decimal Main { get; }
}

/// <summary>One amount.</summary>
internal sealed record SingleValue(decimal Value) : SummaryValue
{
    public override decimal Main => Value;

    public override SummaryValue Negated() => new SingleValue(-Value);
}

/// <summary>The expected path's amount and the range between the minimum and maximum scenario.</summary>
internal sealed record ScenarioValue(decimal Expected, decimal Low, decimal High) : SummaryValue
{
    public override decimal Main => Expected;

    public override SummaryValue Negated() => new ScenarioValue(-Expected, -High, -Low);
}

/// <summary>The futures' percentiles: the most likely, and the bands the summary shows.</summary>
internal sealed record FuturesValue(Percentiles Percentiles) : SummaryValue
{
    public override decimal Main => Percentiles.Median;

    public override SummaryValue Negated() => new FuturesValue(Percentiles.Negated());
}

/// <summary>
/// A value in words, such as the month a milestone is reached, with the range of the scenarios in words: written as it
/// is, from the left of its column.
/// </summary>
/// <param name="Text">The value.</param>
/// <param name="Range">The range of the scenarios, when it has one.</param>
internal sealed record TextValue(string Text, (string Low, string High)? Range = null) : SummaryValue
{
    /// <summary>Not a number: a text value is never added up or turned over.</summary>
    public override decimal Main => 0m;

    public override SummaryValue Negated() => this;
}

/// <summary>
/// The months a milestone is reached in over the futures: the most likely, and the bands the summary shows, each month
/// in words.
/// </summary>
/// <param name="Months">The percentiles of the month, over the futures that reach it.</param>
/// <param name="Name">A month in words.</param>
internal sealed record MonthsValue(Percentiles Months, Func<decimal, string> Name) : SummaryValue
{
    /// <summary>Not a number: the months are never added up or turned over.</summary>
    public override decimal Main => 0m;

    public override SummaryValue Negated() => this;
}

/// <summary>A line of the summary's table: a label and its value, or a line of text alone, and a note after the value.</summary>
internal sealed record SummaryRow(string Label, SummaryValue? Value, bool Indented = false, string? Note = null);

/// <summary>What the summary says of a run: the settings in words and the headline values.</summary>
internal sealed record SummaryContent(IReadOnlyList<string> Settings, IReadOnlyList<SummaryRow> Rows);

/// <summary>A file a run wrote: its path as shown, what it holds, and its rows.</summary>
internal sealed record WrittenFile(string Path, string Description, int? Rows);

/// <summary>
/// The summary after a run: the settings in words, the report's headline values in the website's words, with the range
/// between the scenarios or the futures' percentiles, the files written, and the disclaimer.
/// </summary>
internal static class Summary
{
    /// <summary>
    /// The summary as one text: the settings in words, the futures, the headline values, the files written and the
    /// disclaimer, every line ending in '\n'. It's what the screen shows and what <c>--save-summary</c> keeps.
    /// </summary>
    /// <param name="content">The settings and the headline values.</param>
    /// <param name="futures">The random futures and their seed, when they were run.</param>
    /// <param name="scenarios">Whether there are scenarios, so the values have a range.</param>
    /// <param name="files">What was written: the files, or a sentence when there are none.</param>
    /// <param name="bands">
    /// The bands asked for, from the narrowest to the widest: the summary shows two at most, the narrowest and the widest.
    /// The standard ones without it.
    /// </param>
    /// <param name="percentilesFile">Whether the percentiles file was written, which has every band.</param>
    /// <param name="ending">
    /// Whether the files and the disclaimer end it; a run among others leaves them to the end of the command
    /// (<see cref="Ending"/>).
    /// </param>
    public static string Text(
        SummaryContent content,
        string? futures,
        bool scenarios,
        IReadOnlyList<string> files,
        IReadOnlyList<Band>? bands = null,
        bool percentilesFile = true,
        bool ending = true)
    {
        bands ??= Band.Standard;
        IReadOnlyList<Band> shown = bands.Count <= 2 ? bands : [bands[0], bands[^1]];
        var text = new StringBuilder();
        foreach (var line in content.Settings)
        {
            text.Append(line).Append('\n');
        }

        if (futures is not null)
        {
            text.Append(futures).Append('\n');
        }

        text.Append('\n');
        foreach (var line in Table(content.Rows, futures is not null ? shown : null, scenarios))
        {
            text.Append(line).Append('\n');
        }

        text.Append('\n');
        if (futures is not null && bands.Count > shown.Count)
        {
            text.Append(percentilesFile
                ? $"The percentiles file has all {Number(bands.Count)} bands."
                : $"The summary shows the narrowest and the widest of the {Number(bands.Count)} bands.");
            text.Append("\n\n");
        }

        if (ending)
        {
            text.Append(Ending(files));
        }

        return text.ToString();
    }

    /// <summary>The end of a summary: what was written, then the disclaimer.</summary>
    /// <param name="files">What was written: the files, or a sentence when there are none.</param>
    public static string Ending(IReadOnlyList<string> files)
    {
        var text = new StringBuilder();
        foreach (var line in files)
        {
            text.Append(line).Append('\n');
        }

        text.Append('\n');
        foreach (var line in Words.DisclaimerLines)
        {
            text.Append(line).Append('\n');
        }

        return text.ToString();
    }

    /// <summary>The lines that say what was written: one file with its rows, or each file, with what it holds when they differ.</summary>
    public static IReadOnlyList<string> Files(IReadOnlyList<WrittenFile> files)
    {
        if (files.Count == 1)
        {
            return [files[0].Rows is { } rows ? $"Wrote {files[0].Path} ({Rows(rows)})." : $"Wrote {files[0].Path}."];
        }

        var lines = new List<string>();
        if (files.All(file => file.Rows is not null) && files.Select(file => file.Rows).Distinct().Count() == 1)
        {
            lines.Add($"Wrote {files.Count} files, {Rows(files[0].Rows!.Value)} each:");
            lines.AddRange(files.Select(file => $"  {file.Path}"));
            return lines;
        }

        var width = files.Max(file => file.Path.Length);
        lines.Add($"Wrote {files.Count} files:");
        lines.AddRange(files.Select(file =>
            $"  {file.Path.PadRight(width)}   {file.Description}{(file.Rows is { } rows ? $", {Rows(rows)}" : "")}"));
        return lines;
    }

    /// <summary>A number of rows: 1 row, 360 rows, 2,880 rows.</summary>
    public static string Rows(int rows) => rows == 1 ? "1 row" : $"{Words.Count(rows)} rows";

    /// <summary>The value of a figure at a period: one amount, the range between the scenarios, or the futures' percentiles.</summary>
    public static SummaryValue At<TResult>(ScenarioReport<TResult> scenarios, Figure<TResult> figure, int period, bool real = false)
        where TResult : PeriodResult
    {
        if (scenarios.HasRandomRuns)
        {
            var index = -1;
            for (var point = 0; point < scenarios.RecordedPeriods.Count; point++)
            {
                if (scenarios.RecordedPeriods[point] == period)
                {
                    index = point;
                }
            }

            var bands = scenarios.Bands(figure)[index < 0 ? ^1 : index];
            return new FuturesValue(real ? bands.Real : bands.Nominal);
        }

        return FromPaths(scenarios, result => Pick(figure.Value(result), real), period);
    }

    /// <summary>
    /// The value of an amount of the paths at a period: the expected path's, with the range between the scenarios when
    /// there are any. The futures don't keep it, so with them it's the expected path's alone.
    /// </summary>
    public static SummaryValue FromPaths<TResult>(ScenarioReport<TResult> scenarios, Func<TResult, decimal> value, int period)
        where TResult : PeriodResult
    {
        var expected = value(scenarios.Average[period - 1]);
        if (scenarios is { HasRanges: true, HasRandomRuns: false, Minimum: { } minimum, Maximum: { } maximum })
        {
            var low = value(minimum[period - 1]);
            var high = value(maximum[period - 1]);
            return new ScenarioValue(expected, Math.Min(low, high), Math.Max(low, high));
        }

        return new SingleValue(expected);
    }

    private static decimal Pick(Amount amount, bool real) => real ? amount.Real : amount.Nominal;

    /// <summary>A number of bands in words: three to ten, and digits above.</summary>
    private static string Number(int count) => count switch
    {
        3 => "three",
        4 => "four",
        5 => "five",
        6 => "six",
        7 => "seven",
        8 => "eight",
        9 => "nine",
        10 => "ten",
        _ => Words.Count(count),
    };

    /// <summary>What the summary calls a band: the website's words for the standard ones, and its share for the others.</summary>
    private static string Label(Band band) =>
        band == Band.Likely ? "likely range"
        : band == Band.Wide ? "wide range (8 in 10)"
        : $"middle {band}";

    /// <summary>
    /// The table of headline values: a label column, then the values, amounts from the right and words from the left, then
    /// their ranges, and a note after them. With futures a range per band shown; with scenarios the range between them.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="shown">The bands shown, with futures; <see langword="null"/> without them.</param>
    /// <param name="scenarios">Whether there are scenarios.</param>
    private static List<string> Table(IReadOnlyList<SummaryRow> rows, IReadOnlyList<Band>? shown, bool scenarios)
    {
        var futures = shown is not null;
        var headers = shown is not null ? shown.Select(Label).ToList() : scenarios ? ["range"] : new List<string>();
        var table = rows.Select(row => (Row: row, Cells: row.Value is null ? null : CellsOf(row.Value, shown))).ToList();
        var valued = table.Where(line => line.Cells is not null).Select(line => (line.Row, Cells: line.Cells!)).ToList();
        var labelWidth = valued.Count == 0 ? 0 : valued.Max(line => line.Row.Label.Length + (line.Row.Indented ? 2 : 0));
        var main = futures ? "most likely" : scenarios ? "expected" : "";

        // The values' column is as wide as its widest value; a longer header may stick out to the left by up to two
        // characters, into the gap after the labels, rather than push the values away from them.
        var mainWidth = Math.Max(main.Length - 2, valued.Count == 0 ? 0 : valued.Max(line => line.Cells.Main.Length));

        // A range column is as wide as its widest range, and a column with another after it at least as wide as its header.
        var columns = new List<Column>();
        for (var index = 0; index < headers.Count; index++)
        {
            var ranges = valued.Select(line => line.Cells.Range(index)).OfType<(string Low, string High)>().ToList();
            if (ranges.Count > 0)
            {
                var low = ranges.Max(range => range.Low.Length);
                var high = ranges.Max(range => range.High.Length);
                columns.Add(new Column(index, headers[index], low, high, low + 4 + high));
            }
        }

        for (var index = 0; index < columns.Count - 1; index++)
        {
            columns[index] = columns[index] with { Width = Math.Max(columns[index].Width, columns[index].Header.Length) };
        }

        var noteColumn = 2 + labelWidth + 3 + mainWidth + columns.Sum(column => 3 + column.Width);
        var lines = new List<string>();
        if (main.Length > 0 && columns.Count > 0)
        {
            var header = new StringBuilder(main.PadLeft(2 + labelWidth + 3 + mainWidth));
            foreach (var column in columns)
            {
                header.Append("   ").Append(column.Header.PadRight(column.Width));
            }

            lines.Add(header.ToString().TrimEnd());
        }

        foreach (var (row, cells) in table)
        {
            if (cells is null)
            {
                lines.Add($"  {row.Label}");
                continue;
            }

            var indent = row.Indented ? "  " : "";
            var line = new StringBuilder("  ").Append(indent).Append(row.Label.PadRight(labelWidth - indent.Length))
                .Append("   ").Append(cells.Text ? cells.Main.PadRight(mainWidth) : cells.Main.PadLeft(mainWidth));
            foreach (var column in columns)
            {
                line.Append("   ").Append(cells.Range(column.Index) is { } range
                    ? Range(range, cells.Text, column)
                    : new string(' ', column.Width));
            }

            var text = line.ToString().TrimEnd();
            lines.Add(row.Note is { } note ? $"{text.PadRight(noteColumn)}   {note}" : text);
        }

        return lines;
    }

    /// <summary>A range in its column: amounts with the lows from the right, words from the left.</summary>
    private static string Range((string Low, string High) range, bool text, Column column) => text
        ? $"{range.Low} to {range.High}".PadRight(column.Width)
        : $"{range.Low.PadLeft(column.Low)} to {range.High}".PadRight(column.Width);

    /// <summary>
    /// A value as the table writes it: its main value and ranges as text, and whether they're words. With futures a range
    /// per band shown, without them the scenarios' range.
    /// </summary>
    private static Cells CellsOf(SummaryValue value, IReadOnlyList<Band>? shown) => value switch
    {
        TextValue words => new Cells(words.Text, true, [Differ(words.Range)]),
        MonthsValue months => new Cells(
            months.Name(months.Months.Median),
            true,
            [.. (shown ?? []).Select(band => Differ((months.Name(months.Months[band].Low), months.Name(months.Months[band].High))))]),
        ScenarioValue scenario => new Cells(Words.Money(scenario.Main), false, [Money(Differ(scenario.Low, scenario.High))]),
        FuturesValue futures => new Cells(
            Words.Money(futures.Main),
            false,
            [.. (shown ?? []).Select(band => Money(Differ(futures.Percentiles[band].Low, futures.Percentiles[band].High)))]),
        _ => new Cells(Words.Money(value.Main), false, []),
    };

    private static (string Low, string High)? Money((decimal Low, decimal High)? range) =>
        range is { } amounts ? (Words.Money(amounts.Low), Words.Money(amounts.High)) : null;

    /// <summary>A range in words, when its ends differ.</summary>
    private static (string Low, string High)? Differ((string Low, string High)? range) =>
        range is { } words && words.Low != words.High ? words : null;

    /// <summary>A range of amounts, when its ends differ to the cent.</summary>
    private static (decimal Low, decimal High)? Differ(decimal low, decimal high) =>
        Words.Money(low) == Words.Money(high) ? null : (low, high);

    /// <summary>A value of the table as text: its main value, whether it's words, and its range in each column.</summary>
    private sealed record Cells(string Main, bool Text, IReadOnlyList<(string Low, string High)?> Ranges)
    {
        /// <summary>The range in a column; <see langword="null"/> when it has none there.</summary>
        public (string Low, string High)? Range(int column) => column < Ranges.Count ? Ranges[column] : null;
    }

    /// <summary>A range column of the table: which one, its header, and how wide its lows and the whole column are.</summary>
    private sealed record Column(int Index, string Header, int Low, int High, int Width);
}
