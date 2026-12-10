using System.Globalization;
using System.Text.RegularExpressions;
using InterestEngine.Mortgage;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// Reads the values of a command: amounts, rates and ranges, durations, years, numbers, growths, choices, incomes and
/// loan parts. Each refuses what it can't read with a hint on how to write it, naming where the value was given (a flag
/// such as <c>--contribution</c>, or nothing for a value given by its position).
/// </summary>
/// <remarks>
/// Values are always written with a '.', whatever <c>--decimal</c> says, as that flag is about the output. Thousands
/// separators are refused, as <c>350.000</c> is 350 in English and 350,000 in Dutch. An <c>_</c> between two digits is
/// dropped before a number is read, however many there are, as it can't mean anything else: <c>350_000</c> is 350000.
/// One without a digit on both sides stays, so the number is refused. <c>k</c> and <c>M</c> are refused with the number
/// written out, as <c>m</c> means months in a duration. A rate needs a <c>%</c>, so <c>4</c> and <c>0.04</c> can't be
/// mistaken for each other.
/// </remarks>
internal static partial class ValueReader
{
    /// <summary>The most months a calculation can count: the engines count periods with whole numbers.</summary>
    private const string MostMonths = "2,147,483,647";

    /// <summary>An amount: <c>350000</c>, <c>350_000</c>, <c>1234.56</c> or <c>-200</c>, with at most two decimals and no thousands separators.</summary>
    public static decimal Amount(string what, string text)
    {
        var plain = WithoutUnderscores(text);
        if (AmountPattern().IsMatch(plain) && decimal.TryParse(plain, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
        {
            return amount;
        }

        if (WrittenOut(plain, decimals: 2) is { } written)
        {
            throw new UsageException($"{Quoted(what, text)} isn't an amount: write it out, like {written}.");
        }

        throw new UsageException(
            $"{Quoted(what, text)} isn't an amount: write it with digits and at most two decimals after a '.', without " +
            "thousands separators, like 350000, 350_000 or 1234.56.");
    }

    /// <summary>A rate with a <c>%</c>: <c>4%</c>, <c>4.25%</c>, <c>-1%</c>, as a fraction (0.04).</summary>
    public static decimal Rate(string what, string text)
    {
        if (TryRate(text, out var rate))
        {
            return rate;
        }

        if (TryNumber(text, out var number))
        {
            throw new UsageException($"{Quoted(what, text)} isn't a rate: write it with a %, like {PercentHint(number)}.");
        }

        throw new UsageException($"{Quoted(what, text)} isn't a rate: write it with a %, like 4% or 4.25%.");
    }

    /// <summary>A rate or a range, lowest first: <c>4%</c> or <c>2%..8%</c>.</summary>
    public static RateSetting RateOrRange(string what, string text)
    {
        if (text.Contains("..", StringComparison.Ordinal))
        {
            var ends = text.Split("..");
            if (ends.Length == 2 && TryRate(ends[0], out var minimum) && TryRate(ends[1], out var maximum))
            {
                if (maximum < minimum)
                {
                    throw new UsageException(
                        $"{Quoted(what, text)} is a range from high to low: write it lowest first, like {ends[1]}..{ends[0]}.");
                }

                return new RateSetting { Minimum = minimum, Maximum = maximum };
            }
        }
        else if (TryRate(text, out var rate))
        {
            return new RateSetting { Minimum = rate, Maximum = rate };
        }
        else if (TryNumber(text, out var number))
        {
            throw new UsageException($"{Quoted(what, text)} isn't a rate: write it with a %, like {PercentHint(number)}.");
        }

        throw new UsageException(
            $"{Quoted(what, text)} isn't a rate or range: write a rate with a %, like 4%, or a range lowest first, like 2%..8%.");
    }

    /// <summary>A duration in months: <c>30</c> or <c>30y</c> for years, <c>18m</c> for months.</summary>
    public static int Months(string what, string text)
    {
        var match = DurationPattern().Match(WithoutUnderscores(text));
        if (!match.Success)
        {
            throw new UsageException(
                $"{Quoted(what, text)} isn't a duration: write years as 30 or 30y and months as 18m, like 30y or 18m.");
        }

        var inMonths = match.Groups["unit"].Value == "m";
        if (!decimal.TryParse(match.Groups["number"].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
        {
            throw TooLong(what, text);
        }

        if (number != decimal.Truncate(number))
        {
            if (inMonths)
            {
                throw new UsageException($"{Quoted(what, text)} isn't a whole number of months: write it like 18m.");
            }

            var months = number * 12m;
            var hint = months == decimal.Truncate(months) && months <= int.MaxValue
                ? months.ToString("0", CultureInfo.InvariantCulture) + "m"
                : "18m";
            throw new UsageException($"{Quoted(what, text)} isn't a whole number of years: write part of a year in months, like {hint}.");
        }

        var total = inMonths ? number : number * 12m;
        return total <= int.MaxValue ? (int)total : throw TooLong(what, text);
    }

    /// <summary>A duration in whole years, for an engine that counts in them: <c>30</c>, <c>30y</c>, or <c>24m</c>.</summary>
    public static int Years(string what, string text)
    {
        var match = DurationPattern().Match(WithoutUnderscores(text));
        if (match.Success && match.Groups["number"].Value.Contains('.', StringComparison.Ordinal))
        {
            throw new UsageException($"{Quoted(what, text)} isn't a whole number of years: this counts in whole years, like 30 or 30y.");
        }

        var months = Months(what, text);
        if (months % 12 != 0)
        {
            throw new UsageException($"{Quoted(what, text)} isn't a whole number of years: this counts in whole years, like 30y or 24m.");
        }

        return months / 12;
    }

    /// <summary>A calendar year: <c>2040</c>.</summary>
    public static int Year(string what, string text)
    {
        var plain = WithoutUnderscores(text);
        if (DigitsPattern().IsMatch(plain) && int.TryParse(plain, NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            return year;
        }

        throw new UsageException($"{Quoted(what, text)} isn't a year: write it with digits, like 2040.");
    }

    /// <summary>A whole number, such as the random futures or the seed: <c>1000</c> or <c>10_000</c>.</summary>
    public static int WholeNumber(string what, string text)
    {
        var plain = WithoutUnderscores(text);
        if (!WholePattern().IsMatch(plain))
        {
            throw WrittenOut(plain, decimals: 0) is { } written
                ? new UsageException($"{Quoted(what, text)} isn't a whole number: write it out, like {written}.")
                : new UsageException($"{Quoted(what, text)} isn't a whole number: write it with digits, like 1000 or 10_000.");
        }

        if (!int.TryParse(plain, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
        {
            throw new UsageException(
                $"{Quoted(what, text)} is too large: the engines count with whole numbers, which stop at {MostMonths}.");
        }

        return number;
    }

    /// <summary>A plain number, such as a correlation: <c>0.2</c>, <c>-1</c>.</summary>
    public static decimal Number(string what, string text) =>
        TryNumber(text, out var number)
            ? number
            : throw new UsageException($"{Quoted(what, text)} isn't a number: write it with digits and a '.', like 0.5.");

    /// <summary>A growth: <c>none</c>, <c>inflation</c>, <c>2%</c>, <c>1%+inflation</c> or <c>1%+50%inflation</c>.</summary>
    public static GrowthSetting Growth(string what, string text)
    {
        switch (text)
        {
            case "none":
                return new GrowthSetting { Kind = GrowthKind.Stays };
            case "inflation":
                return new GrowthSetting { Kind = GrowthKind.FollowsInflation };
        }

        var parts = text.Split('+');
        decimal increase = 0m, linkage = 0m;
        var read = parts.Length switch
        {
            1 => TryRate(parts[0], out increase) || TryLinkage(parts[0], out linkage),
            2 => TryRate(parts[0], out increase) && TryLinkage(parts[1], out linkage),
            _ => false,
        };

        return read
            ? new GrowthSetting { Kind = GrowthKind.Custom, AnnualIncrease = increase, InflationLinkage = linkage }
            : throw new UsageException(
                $"{Quoted(what, text)} isn't a growth: write none, inflation, a rate like 2%, or a rate and a share of " +
                "inflation, like 1%+inflation or 1%+50%inflation.");
    }

    /// <summary>One of the choices of an enum, in kebab-case: <c>interest-only</c>; only those in <paramref name="only"/> when given.</summary>
    public static TEnum Choice<TEnum>(string what, string text, IReadOnlyList<TEnum>? only = null)
        where TEnum : struct, Enum
    {
        var choices = only ?? Enum.GetValues<TEnum>();
        foreach (var choice in choices)
        {
            if (string.Equals(Names.Kebab(choice.ToString()), text, StringComparison.OrdinalIgnoreCase))
            {
                return choice;
            }
        }

        throw new UsageException(
            $"{Quoted(what, text)} isn't one of the choices: {Names.Or(choices.Select(choice => Names.Kebab(choice.ToString())))}.");
    }

    /// <summary>The choices of an enum in kebab-case, as a command writes them.</summary>
    public static IEnumerable<string> ChoicesOf<TEnum>(IReadOnlyList<TEnum>? only = null)
        where TEnum : struct, Enum =>
        (only ?? Enum.GetValues<TEnum>()).Select(choice => Names.Kebab(choice.ToString()));

    /// <summary>An income: <c>65000</c>, or <c>amount=65000,growth=2%,from=2030,until=2055</c>.</summary>
    public static IncomeSetting Income(string what, string text)
    {
        if (!text.Contains('=', StringComparison.Ordinal))
        {
            return new IncomeSetting { Amount = Amount(what, text) };
        }

        var pairs = Pairs(what, text, ["amount", "growth", "from", "until"], "amount=65000,from=2030");
        if (!pairs.TryGetValue("amount", out var amount))
        {
            throw new UsageException($"{what} needs amount=, like amount=65000,growth=2%.");
        }

        var income = new IncomeSetting { Amount = Amount($"amount in {what}", amount) };
        if (pairs.TryGetValue("growth", out var growth))
        {
            income.Growth = Growth($"growth in {what}", growth);
        }

        if (pairs.TryGetValue("from", out var from))
        {
            income.FromYear = Year($"from in {what}", from);
        }

        if (pairs.TryGetValue("until", out var until))
        {
            income.UntilYear = Year($"until in {what}", until);
        }

        return income;
    }

    /// <summary>A loan part: <c>principal=50000,rate=3.5%,repayment=interest-only,term=30y</c>, with <c>fixed-period=</c> and <c>deduction-period=</c>.</summary>
    public static MortgagePartSetting Part(string what, string text)
    {
        var pairs = Pairs(what, text, ["principal", "rate", "repayment", "term", "fixed-period", "deduction-period"], "principal=50000,rate=3.5%");
        if (!pairs.TryGetValue("principal", out var principal))
        {
            throw new UsageException($"{what} needs principal=, like principal=50000,rate=3.5%.");
        }

        if (!pairs.TryGetValue("rate", out var rate))
        {
            throw new UsageException($"{what} needs rate=, like principal=50000,rate=3.5%.");
        }

        var part = new MortgagePartSetting
        {
            Principal = Amount($"principal in {what}", principal),
            InterestRate = Rate($"rate in {what}", rate),
        };
        if (pairs.TryGetValue("repayment", out var repayment))
        {
            part.RepaymentType = Choice<MortgageRepaymentType>($"repayment in {what}", repayment);
        }

        if (pairs.TryGetValue("term", out var term))
        {
            part.TermYears = Years($"term in {what}", term);
        }

        if (pairs.TryGetValue("fixed-period", out var fixedPeriod))
        {
            part.FixedRateMonths = Months($"fixed-period in {what}", fixedPeriod);
        }

        if (pairs.TryGetValue("deduction-period", out var deductionPeriod))
        {
            part.InterestDeductionMonths = Months($"deduction-period in {what}", deductionPeriod);
        }

        return part;
    }

    /// <summary>
    /// The bands of the random futures, from the narrowest to the widest: shares with a %, split by commas, like
    /// <c>50%,95%</c>, or <c>fan</c> for <see cref="Band.Fan"/>. A share is above 0% and below 100%, in steps of 0.1%,
    /// and named once.
    /// </summary>
    public static IReadOnlyList<Band> Bands(string what, string text)
    {
        var items = text.Split(',');
        if (text.Length == 0)
        {
            throw new UsageException($"{what} needs the bands: write shares with %, like 50%,95%, or fan.");
        }

        if (items.Any(item => item.Length == 0))
        {
            throw new UsageException($"{Quoted(what, text)} has nothing between two commas: write the shares like 50%,95%.");
        }

        var fan = items.Any(IsFan);
        var bands = new SortedSet<Band>();
        foreach (var item in items.Where(item => !IsFan(item)))
        {
            var band = Share(what, item);
            if (!bands.Add(band))
            {
                throw new UsageException($"{what} names {band} twice: name each band once.");
            }
        }

        if (!fan)
        {
            return [.. bands];
        }

        if (bands.Count > 0)
        {
            throw new UsageException(
                $"{what} takes fan or shares, not both: write {what} fan, or the shares, like " +
                $"{string.Join(',', Band.Fan.Union(bands).Order())}.");
        }

        return Band.Fan;

        static bool IsFan(string item) => item.Equals("fan", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A rate as a fraction: the text with a % and its number divided by 100.</summary>
    public static bool TryRate(string text, out decimal rate)
    {
        rate = 0m;
        if (!text.EndsWith('%') || !TryNumber(text[..^1], out var percent))
        {
            return false;
        }

        rate = percent / 100m;
        return true;
    }

    /// <summary>The key=value pairs of a value such as an income or a loan part, each key at most once.</summary>
    private static Dictionary<string, string> Pairs(string what, string text, string[] keys, string example)
    {
        var pairs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in text.Split(','))
        {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0)
            {
                throw new UsageException($"'{pair}' in {what} isn't key=value: write each value with its key, like {example}.");
            }

            var key = pair[..equals];
            if (!keys.Contains(key))
            {
                throw new UsageException($"'{key}' isn't a key of {what}: its keys are {Names.And(keys)}.");
            }

            if (!pairs.TryAdd(key, pair[(equals + 1)..]))
            {
                throw new UsageException($"{what} gives {key} twice.");
            }
        }

        return pairs;
    }

    /// <summary>One band of <c>--bands</c>: a share with a %, like <c>95%</c>.</summary>
    private static Band Share(string what, string item)
    {
        if (item.EndsWith('%') && TryNumber(item[..^1], out var percent))
        {
            if (percent <= 0m || percent >= 100m)
            {
                var why = percent == 100m
                    ? " All the futures would be just the lowest and the highest; the scenarios give the worst and best case."
                    : percent == 0m ? " The median is always written." : "";
                throw new UsageException($"{what} {item} isn't a band: write a share above 0% and below 100%, like 95%.{why}");
            }

            if (decimal.Round(percent, 1) != percent)
            {
                throw new UsageException($"{what} {item} has too many decimals: a band goes in steps of 0.1%, like 95% or 99.9%.");
            }

            return Band.Of(percent);
        }

        if (TryNumber(item, out var number))
        {
            throw new UsageException($"{Quoted(what, item)} isn't a share: write it with %, like {PercentHint(number)}.");
        }

        throw new UsageException(Suggestions.Closest(item, ["fan"]) is null
            ? $"{Quoted(what, item)} isn't a band: write fan, or shares with %, like 50%,95%."
            : $"{Quoted(what, item)} isn't a band: did you mean fan? Or write shares with %, like 50%,95%.");
    }

    /// <summary>A share of inflation: <c>inflation</c> for all of it, or <c>50%inflation</c>.</summary>
    private static bool TryLinkage(string text, out decimal linkage)
    {
        linkage = 0m;
        if (text == "inflation")
        {
            linkage = 1m;
            return true;
        }

        return text.EndsWith("inflation", StringComparison.Ordinal) && TryRate(text[..^"inflation".Length], out linkage);
    }

    private static bool TryNumber(string text, out decimal number)
    {
        number = 0m;
        var plain = WithoutUnderscores(text);
        return NumberPattern().IsMatch(plain)
            && decimal.TryParse(plain, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>
    /// The text without the <c>_</c> that stand between two digits. One without a digit on both sides stays, so the
    /// patterns, which have no <c>_</c>, refuse the number.
    /// </summary>
    private static string WithoutUnderscores(string text) =>
        text.Contains('_', StringComparison.Ordinal) ? UnderscoresPattern().Replace(text, "") : text;

    /// <summary>
    /// A number with <c>k</c> or <c>M</c> (or <c>K</c> and <c>m</c>) written out with an <c>_</c> between thousands,
    /// like <c>350k</c> as <c>350_000</c>, for a refusal to show; or null when it isn't one, or would still be refused
    /// written out, with more than <paramref name="decimals"/> decimals.
    /// </summary>
    private static string? WrittenOut(string plain, int decimals)
    {
        var match = ScaledPattern().Match(plain);
        if (!match.Success
            || !decimal.TryParse(match.Groups["number"].Value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        var factor = match.Groups["unit"].Value is "k" or "K" ? 1_000m : 1_000_000m;
        if (Math.Abs(number) > decimal.MaxValue / factor)
        {
            return null;
        }

        var value = number * factor;
        return decimal.Round(value, decimals) == value
            ? value.ToString("#,0.############################", CultureInfo.InvariantCulture).Replace(',', '_')
            : null;
    }

    /// <summary>How a number given without a % would be written as a rate: 0.04 as 4%, and 4 or 7.9 as they are.</summary>
    private static string PercentHint(decimal number)
    {
        var percent = number != 0m && Math.Abs(number) < 1m ? number * 100m : number;
        return $"{percent.ToString("0.##########", CultureInfo.InvariantCulture)}%";
    }

    private static UsageException TooLong(string what, string text) =>
        new($"{Quoted(what, text)} is too long: a calculation counts at most {MostMonths} months, as the engines count them " +
            "with whole numbers.");

    /// <summary>A value as a refusal quotes it: with the flag it was given with, or alone for a value by its position.</summary>
    private static string Quoted(string what, string text) => what.Length == 0 ? $"'{text}'" : $"'{text}' for {what}";

    [GeneratedRegex(@"^-?[0-9]+(\.[0-9]{1,2})?$", RegexOptions.CultureInvariant)]
    private static partial Regex AmountPattern();

    [GeneratedRegex(@"^-?[0-9]+(\.[0-9]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"^(?<number>[0-9]+(\.[0-9]+)?)(?<unit>[ym]?)$", RegexOptions.CultureInvariant)]
    private static partial Regex DurationPattern();

    [GeneratedRegex(@"^[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex DigitsPattern();

    [GeneratedRegex(@"^-?[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex WholePattern();

    [GeneratedRegex(@"(?<=[0-9])_+(?=[0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex UnderscoresPattern();

    [GeneratedRegex(@"^(?<number>-?[0-9]+(\.[0-9]+)?)(?<unit>[kKmM])$", RegexOptions.CultureInvariant)]
    private static partial Regex ScaledPattern();
}
