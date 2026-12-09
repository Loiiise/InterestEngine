namespace InterestEngine.ConsoleApp;

/// <summary>How a value becomes a field of a CSV file.</summary>
internal static class CsvFormat
{
    /// <summary>
    /// A number as the CSV writes it: rounded once, half away from zero, to <paramref name="decimals"/> unless
    /// <paramref name="exact"/>, with the decimal mark and without a thousands separator.
    /// </summary>
    public static string Number(decimal value, int decimals, char decimalMark, bool exact = false) =>
        throw new NotImplementedException();

    /// <summary>A text field, quoted as RFC 4180 says when it holds the separator, a quote or a line end.</summary>
    public static string Field(string text, char separator) => throw new NotImplementedException();
}
