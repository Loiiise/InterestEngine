using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// Reads the values of a command: amounts, rates and ranges, durations, years, numbers, growths, choices, incomes and
/// loan parts. Each refuses what it can't read with a hint on how to write it, naming where the value was given (a flag
/// such as <c>--contribution</c> or a value such as <c>&lt;amount&gt;</c>).
/// </summary>
internal static class ValueReader
{
    /// <summary>An amount: <c>350000</c>, <c>1234.56</c> or <c>-200</c>, with at most two decimals and no thousands separators.</summary>
    public static decimal Amount(string what, string text) => throw new NotImplementedException();

    /// <summary>A rate with a <c>%</c>: <c>4%</c>, <c>4.25%</c>, <c>-1%</c>, as a fraction (0.04).</summary>
    public static decimal Rate(string what, string text) => throw new NotImplementedException();

    /// <summary>A rate or a range, lowest first: <c>4%</c> or <c>2%..8%</c>.</summary>
    public static RateSetting RateOrRange(string what, string text) => throw new NotImplementedException();

    /// <summary>A duration in months: <c>30</c> or <c>30y</c> for years, <c>18m</c> for months.</summary>
    public static int Months(string what, string text) => throw new NotImplementedException();

    /// <summary>A duration in whole years, for an engine that counts in them: <c>30</c>, <c>30y</c>, or <c>24m</c>.</summary>
    public static int Years(string what, string text) => throw new NotImplementedException();

    /// <summary>A calendar year: <c>2040</c>.</summary>
    public static int Year(string what, string text) => throw new NotImplementedException();

    /// <summary>A whole number, such as the random futures or the seed.</summary>
    public static int WholeNumber(string what, string text) => throw new NotImplementedException();

    /// <summary>A plain number, such as a correlation: <c>0.2</c>, <c>-1</c>.</summary>
    public static decimal Number(string what, string text) => throw new NotImplementedException();

    /// <summary>A growth: <c>none</c>, <c>inflation</c>, <c>2%</c>, <c>1%+inflation</c> or <c>1%+50%inflation</c>.</summary>
    public static GrowthSetting Growth(string what, string text) => throw new NotImplementedException();

    /// <summary>One of the choices of an enum, in kebab-case: <c>interest-only</c>; only those in <paramref name="only"/> when given.</summary>
    public static TEnum Choice<TEnum>(string what, string text, IReadOnlyList<TEnum>? only = null)
        where TEnum : struct, Enum => throw new NotImplementedException();

    /// <summary>An income: <c>65000</c>, or <c>amount=65000,growth=2%,from=2030,until=2055</c>.</summary>
    public static IncomeSetting Income(string what, string text) => throw new NotImplementedException();

    /// <summary>A loan part: <c>principal=50000,rate=3.5%,repayment=interest-only,term=30y</c>, with <c>fixed-period=</c> and <c>deduction-period=</c>.</summary>
    public static MortgagePartSetting Part(string what, string text) => throw new NotImplementedException();
}
