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

/// <summary>The futures' percentiles: the most likely, the likely range and the wide range.</summary>
internal sealed record FuturesValue(Percentiles Percentiles) : SummaryValue
{
    public override decimal Main => Percentiles.Median;

    public override SummaryValue Negated() =>
        new FuturesValue(new Percentiles(-Percentiles.P90, -Percentiles.P75, -Percentiles.Median, -Percentiles.P25, -Percentiles.P10));
}

/// <summary>A line of the summary's table: a label and its value, or a line of text when there's no value.</summary>
/// <summary>
/// A value in words, such as the month a milestone is reached, with its ranges in words: written as it is, from the left of
/// its column.
/// </summary>
/// <param name="Text">The value.</param>
/// <param name="First">The range of the scenarios, or the likely range of the futures, when it has one.</param>
/// <param name="Second">The wide range of the futures, when it has one.</param>
internal sealed record TextValue(string Text, (string Low, string High)? First = null, (string Low, string High)? Second = null) : SummaryValue
{
    /// <summary>Not a number: a text value is never added up or turned over.</summary>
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
    /// <summary>Writes the summary.</summary>
    /// <param name="writer">Where it goes: standard output, or standard error with <c>-o -</c>.</param>
    /// <param name="content">The settings and the headline values.</param>
    /// <param name="futures">The random futures and their seed, when they were run.</param>
    /// <param name="scenarios">Whether there are scenarios, so the values have a range.</param>
    /// <param name="files">What was written: the files, or a sentence when there are none.</param>
    public static void Write(TextWriter writer, SummaryContent content, string? futures, bool scenarios, IReadOnlyList<string> files)
    {
        writer.Write(Text(content, futures, scenarios, files));
        writer.Flush();
    }

    /// <summary>
    /// The summary as one text: the settings in words, the futures, the headline values, the files written and the
    /// disclaimer, every line ending in '\n'. It's what the screen shows and what <c>--save-summary</c> keeps.
    /// </summary>
    public static string Text(SummaryContent content, string? futures, bool scenarios, IReadOnlyList<string> files)
    {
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
        foreach (var line in Table(content.Rows, futures is not null, scenarios))
        {
            text.Append(line).Append('\n');
        }

        text.Append('\n');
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

    /// <summary>
    /// The table of headline values: a label column, then the values, amounts from the right and words from the left, then
    /// their ranges, and a note after them.
    /// </summary>
    private static List<string> Table(IReadOnlyList<SummaryRow> rows, bool futures, bool scenarios)
    {
        var table = rows.Select(row => (Row: row, Cells: row.Value is null ? null : CellsOf(row.Value))).ToList();
        var valued = table.Where(line => line.Cells is not null).Select(line => (line.Row, Cells: line.Cells!)).ToList();
        var labelWidth = valued.Count == 0 ? 0 : valued.Max(line => line.Row.Label.Length + (line.Row.Indented ? 2 : 0));
        var main = futures ? "most likely" : scenarios ? "expected" : "";

        // The values' column is as wide as its widest value; a longer header may stick out to the left by up to two
        // characters, into the gap after the labels, rather than push the values away from them.
        var mainWidth = Math.Max(main.Length - 2, valued.Count == 0 ? 0 : valued.Max(line => line.Cells.Main.Length));
        var first = valued.Where(line => line.Cells.First is not null).Select(line => line.Cells.First!.Value).ToList();
        var second = valued.Where(line => line.Cells.Second is not null).Select(line => line.Cells.Second!.Value).ToList();
        var firstLow = first.Count == 0 ? 0 : first.Max(range => range.Low.Length);
        var firstHigh = first.Count == 0 ? 0 : first.Max(range => range.High.Length);
        var secondLow = second.Count == 0 ? 0 : second.Max(range => range.Low.Length);
        var secondHigh = second.Count == 0 ? 0 : second.Max(range => range.High.Length);
        var noteColumn = 2 + labelWidth + 3 + mainWidth
            + (first.Count > 0 ? 3 + firstLow + 4 + firstHigh : 0)
            + (second.Count > 0 ? 3 + secondLow + 4 + secondHigh : 0);
        var lines = new List<string>();
        if (main.Length > 0 && first.Count > 0)
        {
            var header = new StringBuilder(main.PadLeft(2 + labelWidth + 3 + mainWidth));
            if (futures)
            {
                header.Append("   ").Append("likely range".PadRight(firstLow + 4 + firstHigh));
                if (second.Count > 0)
                {
                    header.Append("   wide range (8 in 10)");
                }
            }
            else
            {
                header.Append("   range");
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
            if (cells.First is { } likely)
            {
                line.Append("   ").Append(Range(likely, cells.Text, firstLow, firstHigh));
            }
            else if (cells.Second is not null)
            {
                line.Append(' ', 3 + firstLow + 4 + firstHigh);
            }

            if (cells.Second is { } wide)
            {
                line.Append("   ").Append(Range(wide, cells.Text, secondLow, secondHigh));
            }

            var text = line.ToString().TrimEnd();
            lines.Add(row.Note is { } note ? $"{text.PadRight(noteColumn)}   {note}" : text);
        }

        return lines;
    }

    /// <summary>A range in its column: amounts with the lows from the right, words from the left.</summary>
    private static string Range((string Low, string High) range, bool text, int lowWidth, int highWidth) => text
        ? $"{range.Low} to {range.High}".PadRight(lowWidth + 4 + highWidth)
        : $"{range.Low.PadLeft(lowWidth)} to {range.High.PadRight(highWidth)}";

    /// <summary>A value as the table writes it: its main value and ranges as text, and whether they're words.</summary>
    private static Cells CellsOf(SummaryValue value) => value is TextValue words
        ? new Cells(words.Text, true, Differ(words.First), Differ(words.Second))
        : new Cells(Words.Money(value.Main), false, Money(First(value)), Money(Second(value)));

    private static (string Low, string High)? Money((decimal Low, decimal High)? range) =>
        range is { } amounts ? (Words.Money(amounts.Low), Words.Money(amounts.High)) : null;

    /// <summary>A range in words, when its ends differ.</summary>
    private static (string Low, string High)? Differ((string Low, string High)? range) =>
        range is { } words && words.Low != words.High ? words : null;

    /// <summary>A value of the table as text.</summary>
    private sealed record Cells(string Main, bool Text, (string Low, string High)? First, (string Low, string High)? Second);

    /// <summary>The first range of a value, when its ends differ: the scenarios', or the likely range (P25 to P75).</summary>
    private static (decimal Low, decimal High)? First(SummaryValue value) => value switch
    {
        ScenarioValue scenario => Differ(scenario.Low, scenario.High),
        FuturesValue futures => Differ(futures.Percentiles.P25, futures.Percentiles.P75),
        _ => null,
    };

    /// <summary>The second range of a value, when its ends differ: the wide range (P10 to P90).</summary>
    private static (decimal Low, decimal High)? Second(SummaryValue value) =>
        value is FuturesValue futures ? Differ(futures.Percentiles.P10, futures.Percentiles.P90) : null;

    private static (decimal Low, decimal High)? Differ(decimal low, decimal high) =>
        Words.Money(low) == Words.Money(high) ? null : (low, high);
}
