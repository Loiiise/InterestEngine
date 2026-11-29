using System.Globalization;
using System.Reflection;

namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// Published worked examples for the countries OECD Taxing Wages doesn't cover: the income tax plus employee contributions
/// of a single employee without children on an annual gross wage, as an independent source computed it (a tax
/// authority, a payroll calculator, an accountancy journal, Eurostat's net earnings).
/// </summary>
/// <remarks>The examples and their sources are in <c>PublishedExamples.csv</c>, embedded in the test assembly.</remarks>
internal static class PublishedExamples
{
    private static readonly Lazy<IReadOnlyList<PublishedExample>> Rows = new(Read);

    /// <summary>Every example, in the order of the file.</summary>
    public static IReadOnlyList<PublishedExample> All => Rows.Value;

    /// <summary>The income tax plus employee contributions of the version in force in the example's year on its wage.</summary>
    public static decimal Calculate(PublishedExample example)
    {
        var tax = TaxSystemPresets.For(example.Country, example.Year).IncomeTaxIn(example.Year)
            ?? throw new InvalidOperationException($"{example.Country} has no income tax in {example.Year}.");
        return tax.Calculate(new IncomeTaxItems { OwnIncome = example.GrossWage }).Tax;
    }

    private static IReadOnlyList<PublishedExample> Read()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("PublishedExamples.csv")
            ?? throw new InvalidOperationException("PublishedExamples.csv isn't embedded.");
        using var reader = new StreamReader(stream);
        var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return
        [
            .. lines.Where(line => !line.StartsWith('#')).Skip(1).Select(line => line.Split(',')).Select(fields => new PublishedExample(
                Enum.Parse<Country>(fields[0]),
                int.Parse(fields[1], CultureInfo.InvariantCulture),
                decimal.Parse(fields[2], CultureInfo.InvariantCulture),
                decimal.Parse(fields[3], CultureInfo.InvariantCulture),
                fields[4].Length == 0 ? null : int.Parse(fields[4], CultureInfo.InvariantCulture),
                fields[5])),
        ];
    }
}

/// <summary>One example of <see cref="PublishedExamples"/>.</summary>
/// <param name="Country">The country.</param>
/// <param name="Year">The calendar year of the example.</param>
/// <param name="GrossWage">The annual gross wage, in euros.</param>
/// <param name="ExpectedTotal">The income tax plus employee contributions the source gives, in euros.</param>
/// <param name="WageLevel">The wage as a percentage of the average wage, where the source states one.</param>
/// <param name="Source">Where the example is published.</param>
internal sealed record PublishedExample(
    Country Country, int Year, decimal GrossWage, decimal ExpectedTotal, int? WageLevel, string Source);
