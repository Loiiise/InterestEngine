namespace InterestEngine.Data.Tests;

// Every country goes back as far as its complete figures do, with a version for every year. Each version's income tax and
// employee contributions are compared with OECD Taxing Wages, an independent calculation of the same rules, for a single
// person without children at 67, 100 and 167 % of the average wage: within half a percent of the gross wage, unless the
// table of known gaps names what OECD counts that the format can't hold.
public class TaxingWagesTests
{
    /// <summary>How far a version may be from OECD, as a share of the gross wage, when no known gap applies.</summary>
    private const decimal Tolerance = 0.005m;

    public static TheoryData<Country> CoveredCountries => [.. Coverage.FirstYears.Keys.Order()];

    public static TheoryData<Country, int, int> Comparisons => ComparisonsOf(Coverage.FirstYears.Keys);

    [Theory]
    [MemberData(nameof(CoveredCountries))]
    public void A_country_has_a_version_for_every_year_it_covers(Country country) =>
        TaxSystemPresets.Years(country).ShouldBe(Coverage.Years(country));

    [Theory]
    [MemberData(nameof(CoveredCountries))]
    public void A_country_with_figures_is_listed(Country country) => TaxSystemPresets.Countries.ShouldContain(country);

    [Theory]
    [MemberData(nameof(Comparisons))]
    public void A_version_comes_close_to_OECD(Country country, int year, int wageLevel)
    {
        var row = TaxingWages.Row(country, year, wageLevel);

        var difference = TaxingWages.Calculate(row) - row.Total;

        Math.Abs(difference).ShouldBeLessThanOrEqualTo(
            KnownGaps.Of(country, year, wageLevel) ?? Tolerance * row.GrossWage,
            $"{country} {year} at {wageLevel} % of the average wage: {difference:+#,##0;-#,##0} against OECD's {row.Total:#,##0}");
    }

    // The comparison itself: the Dutch file reproduces OECD to the euro, once the pension contributions the Dutch average
    // worker pays are taken off the wage, as they are withheld before the fiscal wage.
    [Theory]
    [InlineData(67)]
    [InlineData(100)]
    [InlineData(167)]
    public void The_Dutch_figures_of_2025_match_OECD_to_the_euro(int wageLevel)
    {
        var row = TaxingWages.Row(Country.Netherlands, 2025, wageLevel);

        TaxingWages.Calculate(row).ShouldBe(row.Total, 1m);
    }

    /// <summary>Every row of OECD's figures in the years the countries cover.</summary>
    private static TheoryData<Country, int, int> ComparisonsOf(IEnumerable<Country> countries)
    {
        var covered = countries.ToHashSet();
        var data = new TheoryData<Country, int, int>();
        foreach (var row in TaxingWages.All.Where(row => covered.Contains(row.Country) && row.Year >= Coverage.FirstYears[row.Country]))
        {
            data.Add(row.Country, row.Year, row.WageLevel);
        }

        return data;
    }
}
