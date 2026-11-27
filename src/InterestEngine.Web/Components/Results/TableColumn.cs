using System.Globalization;
using System.Text;

namespace InterestEngine.Web.Components.Results;

/// <summary>A column of a results table: its heading, its text per row, and its value for a CSV download.</summary>
/// <param name="Header">The heading.</param>
/// <param name="Text">The text of a row, as the page shows it.</param>
/// <param name="Value">The plain value for the CSV; the text when <see langword="null"/>.</param>
public sealed record TableColumn<TRow>(string Header, Func<TRow, string> Text, Func<TRow, decimal?>? Value = null)
{
    /// <summary>Whether a row's value is below zero, to mark it.</summary>
    public Func<TRow, bool>? Negative { get; init; }

    /// <summary>A small tag after the text, such as a milestone reached that year.</summary>
    public Func<TRow, string?>? Tag { get; init; }

    /// <summary>Whether it stays in view when the table scrolls sideways.</summary>
    public bool Sticky { get; init; }
}

/// <summary>Writes a table as CSV, the values plain (a dot for decimals), so a spreadsheet reads them as numbers.</summary>
public static class Csv
{
    /// <summary>The rows under their headings.</summary>
    public static string Of<TRow>(IReadOnlyList<TableColumn<TRow>> columns, IEnumerable<TRow> rows)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(',', columns.Select(column => Quote(column.Header))));
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(',', columns.Select(column => column.Value?.Invoke(row) is { } value
                ? Math.Round(value, 2).ToString(CultureInfo.InvariantCulture)
                : Quote(column.Text(row)))));
        }

        return csv.ToString();
    }

    private static string Quote(string text) => "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
