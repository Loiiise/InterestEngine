using InterestEngine.Data;

namespace InterestEngine.ConsoleApp.Tests;

// Taxes: off until --tax names a country's rules, by its two-letter code or its name, the newest year unless one is
// given; --tax none; and what a taxed calculation needs on the plain base.
public class TaxTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<string, Country> Names =>
    [
        ("at", Country.Austria), ("be", Country.Belgium), ("bg", Country.Bulgaria), ("hr", Country.Croatia),
        ("cy", Country.Cyprus), ("ee", Country.Estonia), ("fi", Country.Finland), ("fr", Country.France),
        ("de", Country.Germany), ("gr", Country.Greece), ("el", Country.Greece), ("ie", Country.Ireland),
        ("it", Country.Italy), ("lv", Country.Latvia), ("lt", Country.Lithuania), ("lu", Country.Luxembourg),
        ("mt", Country.Malta), ("nl", Country.Netherlands), ("pt", Country.Portugal), ("sk", Country.Slovakia),
        ("si", Country.Slovenia), ("es", Country.Spain), ("eu", Country.EuropeanUnion),
        ("netherlands", Country.Netherlands), ("germany", Country.Germany), ("european-union", Country.EuropeanUnion),
        ("NL", Country.Netherlands),
    ];

    [Theory]
    [MemberData(nameof(Names))]
    public void A_country_is_named_by_its_code_or_its_name(string name, Country country)
    {
        var expected = Expected.Savings(10_000m, 0.05m, 30);
        expected.Taxed = true;
        expected.TaxRules = Expected.Rules(country);

        _console.SettingsOf("savings", "10000", "5%", "30", "--tax", name).ShouldBeSettings(expected);
    }

    [Fact]
    public void A_year_picks_the_rules_of_that_year()
    {
        var expected = Expected.Savings(10_000m, 0.05m, 30);
        expected.Taxed = true;
        expected.TaxRules = Expected.Rules(Country.Netherlands, 2025);

        _console.SettingsOf("savings", "10000", "5%", "30", "--tax", "nl:2025").ShouldBeSettings(expected);
    }

    [Fact]
    public void A_year_after_the_newest_figures_takes_the_newest()
    {
        var expected = Expected.Savings(10_000m, 0.05m, 30);
        expected.Taxed = true;
        expected.TaxRules = Expected.Rules(Country.Netherlands);

        _console.SettingsOf("savings", "10000", "5%", "30", "--tax", "nl:2040").ShouldBeSettings(expected);
    }

    [Fact]
    public void A_year_before_the_first_figures_is_refused_with_the_first_year() =>
        _console.Refusal("savings", "10000", "5%", "30", "--tax", "nl:1990").ShouldContain("2001");

    [Fact]
    public void An_unknown_country_is_refused_with_the_countries()
    {
        var message = _console.Refusal("savings", "10000", "5%", "30", "--tax", "xx");

        message.ShouldContain("'xx'");
        message.ShouldContain("nl");
        message.ShouldContain("european-union");
    }

    [Fact]
    public void None_takes_taxes_off()
    {
        _console.SettingsOf<MortgageSettings>("mortgage", "--example", "--tax", "none").Taxed.ShouldBeFalse();
        _console.SettingsOf("savings", "10000", "5%", "30", "--tax", "none").ShouldBeSettings(Expected.Savings(10_000m, 0.05m, 30));
    }

    [Fact]
    public void Another_country_replaces_the_examples_rules()
    {
        var expected = Expected.Example(new PensionSettings());
        expected.TaxRules = Expected.Rules(Country.Germany);

        _console.SettingsOf("pension", "--example", "--tax", "de").ShouldBeSettings(expected);
    }

    [Fact]
    public void A_taxed_mortgage_on_the_plain_base_needs_an_income_and_a_home_value()
    {
        var message = _console.Refusal("mortgage", "350000", "4%", "--tax", "nl");
        message.ShouldContain("--income");
        message.ShouldContain("--home-value");

        _console.Refusal("mortgage", "350000", "4%", "--tax", "nl", "--income", "65000").ShouldContain("--home-value");
        _console.Refusal("mortgage", "350000", "4%", "--tax", "nl", "--home-value", "400000").ShouldContain("--income");
    }

    [Fact]
    public void A_taxed_pension_on_the_plain_base_needs_a_salary() =>
        _console.Refusal("pension", "5000", "5%", "25", "20", "--tax", "nl")
            .ShouldBe("A taxed pension needs your salary, for the room to deduct (jaarruimte): add --salary, like --salary 60000.");

    [Fact]
    public void The_loan_is_never_taxed() => _console.Refusal("loan", "15000", "7.9%", "5", "--tax", "nl").ShouldContain("--tax isn't a flag of loan");
}
