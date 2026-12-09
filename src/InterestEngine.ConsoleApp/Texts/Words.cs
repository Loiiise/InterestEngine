using System.Globalization;
using System.Text;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>How the program writes numbers, rates, durations, sizes and times on the screen, rounded only here.</summary>
internal static class Words
{
    private static readonly string[] MonthNames =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    /// <summary>The disclaimer that ends help and every summary.</summary>
    public const string Disclaimer =
        "Not financial advice: this tool runs calculations based on your input. Although presets and approximations of " +
        "historic data are included in the program, these are merely indicators and give no guarantee about the past or " +
        "the future.";

    /// <summary>The width help and the summary wrap their paragraphs at.</summary>
    public const int Width = 95;

    /// <summary>An amount with a comma between thousands, to cents: 206,958.99.</summary>
    public static string Money(decimal amount)
    {
        var rounded = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        return (rounded == 0m ? 0m : rounded).ToString("N2", CultureInfo.InvariantCulture);
    }

    /// <summary>A whole number with a comma between thousands: 1,000.</summary>
    public static string Count(long count) => count.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>A rate as a percentage, without trailing zeros: 0.079 as 7.9%.</summary>
    public static string Percent(decimal rate) =>
        Math.Round(rate * 100m, 6, MidpointRounding.AwayFromZero).ToString("0.######", CultureInfo.InvariantCulture) + "%";

    /// <summary>A rate or a range: 5%, or 2% to 8%.</summary>
    public static string Rate(RateSetting rate) =>
        rate.IsFixed ? Percent(rate.Minimum) : $"{Percent(rate.Minimum)} to {Percent(rate.Maximum)}";

    /// <summary>Whether a rate is zero, as inflation is when there is none.</summary>
    public static bool IsNone(RateSetting rate) => rate.Minimum == 0m && rate.Maximum == 0m;

    /// <summary>A number of years: 1 year, 30 years.</summary>
    public static string Years(long years) => years == 1 ? "1 year" : $"{Count(years)} years";

    /// <summary>A number of months, in years when they make whole years: 5 years, 18 months.</summary>
    public static string Duration(long months) =>
        months % 12 == 0 && months > 0 ? Years(months / 12)
        : months == 1 ? "1 month"
        : $"{Count(months)} months";

    /// <summary>A month of a calculation that starts in January of a year, as a calendar month: December 2030.</summary>
    public static string Month(int startYear, int month) =>
        $"{MonthNames[(month - 1) % 12]} {((long)startYear + ((month - 1) / 12)).ToString(CultureInfo.InvariantCulture)}";

    /// <summary>A size in bytes to two significant digits, in decimal units: 5.8 GB, 290 MB.</summary>
    public static string Size(double bytes)
    {
        string[] units = ["bytes", "KB", "MB", "GB", "TB", "PB", "EB"];
        var unit = 0;
        var value = Math.Max(bytes, 0d);
        while (true)
        {
            var rounded = Significant(value);
            if (rounded < 1000d || unit == units.Length - 1)
            {
                var text = unit == 0
                    ? Math.Round(value).ToString("0", CultureInfo.InvariantCulture)
                    : rounded.ToString(rounded < 10d ? "0.0" : "0", CultureInfo.InvariantCulture);
                return $"{text} {units[unit]}";
            }

            value /= 1000d;
            unit++;
        }
    }

    /// <summary>A time ahead, roughly: about 3 seconds, about 24 minutes, about 2 hours.</summary>
    public static string About(TimeSpan time)
    {
        var seconds = time.TotalSeconds;
        return seconds < 59.5 ? $"about {Unit(Math.Max(1d, seconds), "second")}"
            : seconds < 3570d ? $"about {Unit(seconds / 60d, "minute")}"
            : seconds < 47.5 * 3600d ? $"about {Unit(seconds / 3600d, "hour")}"
            : seconds < 364.5 * 86400d ? $"about {Unit(seconds / 86400d, "day")}"
            : $"about {Unit(seconds / (365.25 * 86400d), "year")}";
    }

    /// <summary>A time that has passed: 2.9 seconds, 3.2 minutes.</summary>
    public static string Took(TimeSpan time) =>
        time.TotalSeconds < 60d ? $"{time.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} seconds"
        : time.TotalMinutes < 60d ? $"{time.TotalMinutes.ToString("0.0", CultureInfo.InvariantCulture)} minutes"
        : $"{time.TotalHours.ToString("0.0", CultureInfo.InvariantCulture)} hours";

    /// <summary>
    /// A text wrapped at a width, every line after the first starting with <paramref name="indent"/>. A line end in the
    /// text starts a new line, which keeps its own leading spaces; a line that fits stays as it is, so the spaces that
    /// line up a table survive.
    /// </summary>
    public static IEnumerable<string> Wrap(string text, int width = Width, string indent = "")
    {
        var first = true;
        foreach (var paragraph in text.Split('\n'))
        {
            var start = first ? "" : indent;
            if (start.Length + paragraph.TrimEnd().Length <= width)
            {
                yield return start + paragraph.TrimEnd();
                first = false;
                continue;
            }

            var lead = paragraph.Length - paragraph.TrimStart(' ').Length;
            var line = new StringBuilder(start).Append(' ', lead);
            var empty = true;
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!empty && line.Length + 1 + word.Length > width)
                {
                    yield return line.ToString();
                    line.Clear().Append(indent).Append(' ', lead);
                    empty = true;
                }

                if (!empty)
                {
                    line.Append(' ');
                }

                line.Append(word);
                empty = false;
            }

            yield return line.ToString().TrimEnd();
            first = false;
        }
    }

    /// <summary>The disclaimer's lines, wrapped.</summary>
    public static IEnumerable<string> DisclaimerLines => Wrap(Disclaimer);

    /// <summary>
    /// A word as a shell takes it back: as it is when it holds only characters no shell reads its own way, otherwise in
    /// single quotes, with a quote in it written as '\''.
    /// </summary>
    public static string Quoted(string word) =>
        word.Length > 0 && word.All(character => char.IsAsciiLetterOrDigit(character) || "_-.,:/=%+@".Contains(character))
            ? word
            : "'" + word.Replace("'", "'\\''", StringComparison.Ordinal) + "'";

    private static string Unit(double value, string unit)
    {
        var whole = (long)Math.Round(value, MidpointRounding.AwayFromZero);
        return whole == 1 ? $"1 {unit}" : $"{Count(whole)} {unit}s";
    }

    /// <summary>A number rounded to two significant digits.</summary>
    private static double Significant(double value)
    {
        if (value <= 0d)
        {
            return 0d;
        }

        var digits = (int)Math.Floor(Math.Log10(value)) + 1;
        var scale = Math.Pow(10d, 2 - digits);
        return Math.Round(value * scale, MidpointRounding.AwayFromZero) / scale;
    }
}
