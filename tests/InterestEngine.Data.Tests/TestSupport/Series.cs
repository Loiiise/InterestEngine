using InterestEngine.Data.Rates;

namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>Rate series made up in the tests: from the rates of consecutive years, from years and rates, or generated.</summary>
internal static class Series
{
    /// <summary>The date the made-up figures were known on.</summary>
    public static readonly DateOnly KnownOn = new(2026, 11, 30);

    /// <summary>A source for made-up figures.</summary>
    public static readonly Source[] Sources = [new("A test", "https://example.org/rates")];

    /// <summary>A note for made-up figures.</summary>
    public static readonly LocalizedText[] Notes = [new("Made up for a test.", "Verzonnen voor een test.")];

    /// <summary>A Dutch series of the rates of consecutive years, from <paramref name="firstYear"/>.</summary>
    public static RateSeries Of(RateKind kind, int firstYear, params decimal[] rates) =>
        new(Country.Netherlands, kind, rates.Select((rate, index) => new YearRate(firstYear + index, rate)), KnownOn, Sources, Notes);

    /// <summary>A Dutch series of the given years and rates, which may leave years out.</summary>
    public static RateSeries With(RateKind kind, params (int Year, decimal Rate)[] years) =>
        new(Country.Netherlands, kind, years.Select(year => new YearRate(year.Year, year.Rate)), KnownOn, Sources, Notes);

    /// <summary>Inflation of consecutive years.</summary>
    public static RateSeries Inflation(int firstYear, params decimal[] rates) => Of(RateKind.Inflation, firstYear, rates);

    /// <summary>A savings rate of consecutive years.</summary>
    public static RateSeries Savings(int firstYear, params decimal[] rates) => Of(RateKind.Savings, firstYear, rates);

    /// <summary>The same series with every rate moved by <paramref name="shift"/>: the same order, another level.</summary>
    public static RateSeries Shifted(RateSeries series, decimal shift) =>
        new(series.Country, series.Kind, series.Years.Select(year => year with { Rate = year.Rate + shift }), KnownOn, Sources, Notes);

    /// <summary>The same series with only the years from <paramref name="fromYear"/> to <paramref name="toYear"/>.</summary>
    public static RateSeries Between(RateSeries series, int fromYear, int toYear) =>
        new(series.Country, series.Kind, series.Years.Where(year => year.Year >= fromYear && year.Year <= toYear), KnownOn, Sources, Notes);

    /// <summary>
    /// An inflation and a savings rate generated the way the random scenario moves rates: two hidden standard normal
    /// positions that keep <paramref name="persistence"/> of themselves every year and take a fresh shock, the savings
    /// rate's sharing <paramref name="correlation"/> with inflation's, placed in a range by the normal distribution.
    /// </summary>
    public static (RateSeries Inflation, RateSeries Interest) Moving(double persistence, double correlation, int years, int seed)
    {
        var random = new Random(seed);
        double Normal() => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());

        var fresh = Math.Sqrt(1 - persistence * persistence);
        var own = Math.Sqrt(1 - correlation * correlation);
        var inflation = Normal();
        var interest = correlation * inflation + own * Normal();
        var inflationRates = new decimal[years];
        var interestRates = new decimal[years];
        for (var year = 0; year < years; year++)
        {
            if (year > 0)
            {
                var shock = Normal();
                inflation = persistence * inflation + fresh * shock;
                interest = persistence * interest + fresh * (correlation * shock + own * Normal());
            }

            inflationRates[year] = Math.Round(0.01m + 0.03m * (decimal)StandardNormal.Cdf(inflation), 8);
            interestRates[year] = Math.Round(0.02m + 0.04m * (decimal)StandardNormal.Cdf(interest), 8);
        }

        return (Of(RateKind.Inflation, 1000, inflationRates), Of(RateKind.Savings, 1000, interestRates));
    }
}
