using System.Globalization;
using InterestEngine.Core;

namespace InterestEngine.Web.Formatting;

/// <summary>
/// How amounts, rates and months are written. They follow the language the site runs in: €1,234 in English and € 1.234
/// in Dutch. The currency comes from the settings, through one place, so a second currency only needs adding here.
/// </summary>
public static class Formats
{
    private static CultureInfo Culture => CultureInfo.CurrentCulture;

    private static bool Dutch => Culture.TwoLetterISOLanguageName == "nl";

    /// <summary>The symbol of a currency.</summary>
    public static string Symbol(Currency currency) => currency switch
    {
        Currency.EUR => "€",
        _ => currency.ToString(),
    };

    /// <summary>An amount with its currency: €1,234 or −€1,234.56.</summary>
    public static string Money(decimal amount, Currency currency = Currency.EUR, int decimals = 0)
    {
        var number = Math.Abs(Math.Round(amount, decimals, MidpointRounding.AwayFromZero)).ToString($"N{decimals}", Culture);
        var sign = amount < 0m && number.Any(digit => digit is >= '1' and <= '9') ? "−" : "";
        return Dutch ? $"{sign}{Symbol(currency)} {number}" : $"{sign}{Symbol(currency)}{number}";
    }

    /// <summary>An amount rounded to what's worth saying: to the thousand from €10,000, to the hundred from €1,000.</summary>
    public static string About(decimal amount, Currency currency = Currency.EUR)
    {
        var step = Math.Abs(amount) switch { >= 10_000m => 1_000m, >= 1_000m => 100m, _ => 10m };
        return Money(Math.Round(amount / step, MidpointRounding.AwayFromZero) * step, currency);
    }

    /// <summary>An amount in short, for an axis or a range: €12k, €1.2M (Dutch: € 1,2 mln).</summary>
    public static string Short(decimal amount, Currency currency = Currency.EUR)
    {
        var size = Math.Abs(amount);
        var sign = amount < 0m ? "−" : "";
        var space = Dutch ? " " : "";
        string number = size switch
        {
            >= 1_000_000m => (size / 1_000_000m).ToString(size >= 10_000_000m ? "0" : "0.#", Culture) + (Dutch ? " mln" : "M"),
            >= 1_000m => (size / 1_000m).ToString(size >= 10_000m ? "0" : "0.#", Culture) + "k",
            _ => size.ToString("0", Culture),
        };
        return number == "0" ? $"{Symbol(currency)}{space}0" : $"{sign}{Symbol(currency)}{space}{number}";
    }

    /// <summary>A rate given as a fraction, as a percentage: 0.05 is 5% (5,0% in Dutch with one decimal).</summary>
    public static string Percent(decimal fraction, int decimals = 1) =>
        (fraction * 100m).ToString($"0.{new string('#', decimals)}", Culture).Replace('-', '−') + "%";

    /// <summary>A plain number with thousands separators: 1,000.</summary>
    public static string Number(decimal value, int decimals = 0) => value.ToString($"N{decimals}", Culture);

    /// <summary>A month of the plan as a month and a calendar year, such as March 2027.</summary>
    public static string Month(int startYear, int month)
    {
        var date = new DateTime(startYear + ((month - 1) / 12), ((month - 1) % 12) + 1, 1);
        return date.ToString("MMMM yyyy", Culture);
    }

    /// <summary>A month of the plan in short, such as Mar 2027.</summary>
    public static string ShortMonth(int startYear, int month)
    {
        var date = new DateTime(startYear + ((month - 1) / 12), ((month - 1) % 12) + 1, 1);
        return date.ToString("MMM yyyy", Culture);
    }

    /// <summary>A duration the way an estimate says it: 1 second, 6 seconds, 2 minutes.</summary>
    public static (int Count, bool Minutes) Duration(TimeSpan duration) =>
        duration.TotalSeconds < 90
            ? ((int)Math.Max(1, Math.Round(duration.TotalSeconds)), false)
            : ((int)Math.Round(duration.TotalMinutes), true);
}
