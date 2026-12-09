using System.Globalization;

namespace InterestEngine.ConsoleApp;

/// <summary>How a value becomes a field of a CSV file.</summary>
internal static class CsvFormat
{
    /// <summary>
    /// A number as the CSV writes it: rounded once, half away from zero, to <paramref name="decimals"/> unless
    /// <paramref name="exact"/>, with the decimal mark and without a thousands separator. A number that rounds to zero is
    /// written without a minus.
    /// </summary>
    public static string Number(decimal value, int decimals, char decimalMark, bool exact = false)
    {
        string text;
        if (exact)
        {
            text = (value == 0m ? 0m : value).ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
            if (rounded == 0m)
            {
                rounded = 0m;
            }

            text = rounded.ToString(decimals == 0 ? "0" : "0." + new string('0', decimals), CultureInfo.InvariantCulture);
        }

        return decimalMark == '.' ? text : text.Replace('.', decimalMark);
    }

    /// <summary>A whole number, such as a period or a year.</summary>
    public static string Whole(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>A text field, quoted as RFC 4180 says when it holds the separator, a quote or a line end.</summary>
    public static string Field(string text, char separator) =>
        text.Contains(separator, StringComparison.Ordinal) || text.AsSpan().IndexOfAny('"', '\n', '\r') >= 0
            ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : text;
}
