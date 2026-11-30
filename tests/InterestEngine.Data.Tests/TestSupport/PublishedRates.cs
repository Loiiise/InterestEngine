using System.Globalization;
using System.Reflection;
using InterestEngine.Data.Rates;

namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// Yearly rates as the countries' own statistics offices, central banks or the ECB published them, apart from the Eurostat
/// and ECB databases the files are made from: an independent check of the download and the averaging.
/// </summary>
/// <remarks>The figures and their sources are in <c>PublishedRates.csv</c>, embedded in the test assembly.</remarks>
internal static class PublishedRates
{
    private static readonly Lazy<IReadOnlyList<PublishedRate>> Rows = new(Read);

    /// <summary>Every published figure, in the order of the file.</summary>
    public static IReadOnlyList<PublishedRate> All => Rows.Value;

    private static IReadOnlyList<PublishedRate> Read()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("PublishedRates.csv")
            ?? throw new InvalidOperationException("PublishedRates.csv isn't embedded.");
        using var reader = new StreamReader(stream);
        var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return
        [
            .. lines.Where(line => !line.StartsWith('#')).Skip(1).Select(line => line.Split(',')).Select(fields => new PublishedRate(
                Enum.Parse<Country>(fields[0]),
                Enum.Parse<RateKind>(fields[1]),
                int.Parse(fields[2], CultureInfo.InvariantCulture),
                decimal.Parse(fields[3], CultureInfo.InvariantCulture) / 100m,
                fields[4],
                fields[5])),
        ];
    }
}

/// <summary>A rate as a publication states it, as a fraction.</summary>
public sealed record PublishedRate(Country Country, RateKind Kind, int Year, decimal Rate, string Source, string Url)
{
    public override string ToString() => $"{Country} {Kind} {Year}";
}
