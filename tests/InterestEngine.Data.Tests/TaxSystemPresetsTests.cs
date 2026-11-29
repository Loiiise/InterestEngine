namespace InterestEngine.Data.Tests;

// The presets hold a version for every year of figures. For finds the version in force in a year: the newest from that
// year or before it, the newest for every later year, and none before the oldest. Every version is built once.
public class TaxSystemPresetsTests
{
    public static TheoryData<Country> AllCountries => [.. Enum.GetValues<Country>()];

    // A calendar year and the year of the Dutch version in force in it.
    public static TheoryData<int, int> DutchVersions => new()
    {
        { 2001, 2001 },
        { 2015, 2015 },
        { 2025, 2025 },
        { 2026, 2026 },
        { 2027, 2026 },
        { 2030, 2026 },
        { 2100, 2026 },
    };

    public static TheoryData<Country, int> EveryVersion => Versions();

    [Fact]
    public void The_countries_with_figures_include_the_Netherlands() =>
        TaxSystemPresets.Countries.ShouldContain(Country.Netherlands);

    [Fact]
    public void The_countries_come_in_the_order_of_the_enum() =>
        TaxSystemPresets.Countries.ShouldBe(TaxSystemPresets.Countries.Order());

    [Theory]
    [MemberData(nameof(AllCountries))]
    public void A_country_has_years_exactly_when_it_has_figures(Country country)
    {
        var years = TaxSystemPresets.Years(country);

        (years.Count > 0).ShouldBe(TaxSystemPresets.Countries.Contains(country));
        if (years.Count == 0)
        {
            Should.Throw<ArgumentException>(() => TaxSystemPresets.For(country, 2026));
            Should.Throw<ArgumentException>(() => TaxSystemPresets.Newest(country));
            Should.Throw<ArgumentException>(() => TaxSystemPresets.Version(country, 2026));
        }
    }

    [Fact]
    public void The_years_come_oldest_first() => TaxSystemPresets.Years(Country.Netherlands).ShouldBe([.. Enumerable.Range(2001, 26)]);

    [Fact]
    public void An_undefined_country_is_rejected()
    {
        const Country undefined = (Country)999;

        Should.Throw<ArgumentOutOfRangeException>(() => TaxSystemPresets.Years(undefined));
        Should.Throw<ArgumentOutOfRangeException>(() => TaxSystemPresets.For(undefined, 2026));
        Should.Throw<ArgumentOutOfRangeException>(() => TaxSystemPresets.Newest(undefined));
        Should.Throw<ArgumentOutOfRangeException>(() => TaxSystemPresets.Version(undefined, 2026));
    }

    [Theory]
    [MemberData(nameof(DutchVersions))]
    public void For_finds_the_newest_version_from_the_year_or_before_it(int year, int versionYear)
    {
        TaxSystemPresets.Version(Country.Netherlands, year).Year.ShouldBe(versionYear);
        TaxSystemPresets.For(Country.Netherlands, year).ShouldBeSameAs(TaxSystemPresets.For(Country.Netherlands, versionYear));
    }

    [Fact]
    public void A_year_before_the_oldest_version_is_rejected()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => TaxSystemPresets.For(Country.Netherlands, 2000));
        Should.Throw<ArgumentOutOfRangeException>(() => TaxSystemPresets.Version(Country.Netherlands, 2000));
    }

    [Fact]
    public void Every_version_is_built_once()
    {
        TaxSystemPresets.For(Country.Netherlands, 2025).ShouldBeSameAs(TaxSystemPresets.For(Country.Netherlands, 2025));
        TaxSystemPresets.For(Country.Netherlands, 2026).ShouldNotBeSameAs(TaxSystemPresets.For(Country.Netherlands, 2025));
    }

    [Fact]
    public void Newest_is_the_version_of_the_latest_figures() =>
        TaxSystemPresets.Newest(Country.Netherlands).ShouldBeSameAs(TaxSystemPresets.For(Country.Netherlands, 2026));

    [Fact]
    public void A_version_says_its_country_and_year()
    {
        var version = TaxSystemPresets.Version(Country.Netherlands, 2030);

        version.Country.ShouldBe(Country.Netherlands);
        version.Year.ShouldBe(2026);
        version.KnownOn.ShouldBe(new DateOnly(2026, 11, 20));
    }

    [Theory]
    [MemberData(nameof(EveryVersion))]
    public void Every_version_is_valid(Country country, int year) =>
        Should.NotThrow(() => TaxSystemPresets.For(country, year).Validate());

    [Theory]
    [MemberData(nameof(EveryVersion))]
    public void Every_version_says_where_its_figures_come_from_and_what_it_holds(Country country, int year)
    {
        var version = TaxSystemPresets.Version(country, year);

        version.Sources.ShouldNotBeEmpty();
        version.Sources.ShouldAllBe(source => !string.IsNullOrWhiteSpace(source.Title)
            && source.Url.StartsWith("https://", StringComparison.Ordinal)
            && Uri.IsWellFormedUriString(source.Url, UriKind.Absolute));
        version.Notes.ShouldNotBeEmpty();
        version.Notes.Concat(version.LeftOut).ShouldAllBe(note => !string.IsNullOrWhiteSpace(note.En));
        // A budget law can fix a year's figures in the last days of the year before.
        version.KnownOn.Year.ShouldBeGreaterThanOrEqualTo(year - 1);
    }

    // A plan taxes a household's holdings together, every year from the version's own to well after its last decided rule.
    [Theory]
    [MemberData(nameof(EveryVersion))]
    public void Every_version_can_tax_a_households_holdings_together(Country country, int year)
    {
        var system = TaxSystemPresets.For(country, year);
        var items = new CapitalTaxItems
        {
            Holdings =
            [
                new(AssetClass.Savings, new CapitalTaxYear { OpeningBalance = 100_000m, Return = 2_000m }),
                new(AssetClass.Investments, new CapitalTaxYear { OpeningBalance = 200_000m, Return = 10_000m }),
                new(AssetClass.RealEstate, new CapitalTaxYear { OpeningBalance = 300_000m, Return = 12_000m }),
            ],
            Debts = 50_000m,
            DebtInterest = 2_000m,
        };

        for (var taxYear = year; taxYear <= Math.Max(year, 2026) + 10; taxYear++)
        {
            Should.NotThrow(() => system.CapitalTaxOn(taxYear, items), $"{country} {year}, in {taxYear}");
        }
    }

    [Theory]
    [MemberData(nameof(EveryVersion))]
    public void The_rules_of_a_version_build_the_system_For_gives(Country country, int year) =>
        TaxSystemPresets.Version(country, year).Rules.ToTaxSystem().ShouldHaveTheRulesOf(TaxSystemPresets.For(country, year));

    [Fact]
    public void Every_version_gives_rules_of_their_own_to_edit()
    {
        var first = TaxSystemPresets.Version(Country.Netherlands, 2026);
        first.Rules.IncomeTax.Clear();
        first.Rules.Savings[0].Allowance = 1m;

        var second = TaxSystemPresets.Version(Country.Netherlands, 2026);

        second.Rules.IncomeTax.Count.ShouldBe(1);
        second.Rules.Savings[0].Allowance.ShouldBe(59_357m);
        TaxSystemPresets.For(Country.Netherlands, 2026).IncomeTax.Count.ShouldBe(1);
    }

    /// <summary>Every country with figures and every year of its versions.</summary>
    private static TheoryData<Country, int> Versions()
    {
        var data = new TheoryData<Country, int>();
        foreach (var country in TaxSystemPresets.Countries)
        {
            foreach (var year in TaxSystemPresets.Years(country))
            {
                data.Add(country, year);
            }
        }

        return data;
    }
}
