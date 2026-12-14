namespace InterestEngine.Runner.Tests;

// The names a settings file gives what it makes, and how names compare.
public class SettingsNamesTests
{
    [Theory]
    [InlineData(EngineKind.CompoundInterest, "Compound interest")]
    [InlineData(EngineKind.Mortgage, "Mortgage")]
    [InlineData(EngineKind.Pension, "Pension")]
    [InlineData(EngineKind.Loan, "Loan")]
    [InlineData(EngineKind.Plan, "Plan")]
    public void An_engine_is_named_after_its_page(EngineKind kind, string name) => SettingsNames.English.Engine(kind).ShouldBe(name);

    [Fact]
    public void An_inflation_setting_is_named_after_the_dutch_history() => SettingsNames.English.Inflation.ShouldBe("Dutch history");

    [Fact]
    public void A_tax_setting_is_named_after_its_figures()
    {
        SettingsNames.English.Tax(TaxChoice.Newest(Country.Netherlands)).ShouldBe("Netherlands (newest)");
        SettingsNames.English.Tax(TaxChoice.Of(Country.Germany, 2025)).ShouldBe("Germany 2025");
        SettingsNames.English.Tax(TaxChoice.Newest(Country.EuropeanUnion)).ShouldBe("European Union (newest)");
        SettingsNames.English.Tax(TaxChoice.Blank()).ShouldBe("Blank rules");
    }

    [Fact]
    public void Every_country_gets_a_name_without_capitals_run_together()
    {
        foreach (var country in Enum.GetValues<Country>())
        {
            var name = SettingsNames.English.Tax(TaxChoice.Newest(country));

            name.ShouldEndWith(" (newest)");
            name.ShouldNotMatch("[a-z][A-Z]");
        }
    }

    [Fact]
    public void Names_of_ones_own_come_from_what_is_given()
    {
        var dutch = new SettingsNames(kind => $"NL {kind}", "Nederlandse geschiedenis", choice => $"NL {choice.Kind}");

        dutch.Engine(EngineKind.Mortgage).ShouldBe("NL Mortgage");
        dutch.Inflation.ShouldBe("Nederlandse geschiedenis");
        dutch.Tax(TaxChoice.Blank()).ShouldBe("NL Blank");
    }

    [Fact]
    public void Names_of_ones_own_need_every_part()
    {
        Should.Throw<ArgumentNullException>(() => new SettingsNames(null!, "x", _ => "y"));
        Should.Throw<ArgumentNullException>(() => new SettingsNames(_ => "x", null!, _ => "y"));
        Should.Throw<ArgumentNullException>(() => new SettingsNames(_ => "x", "y", null!));
        Should.Throw<ArgumentNullException>(() => SettingsNames.English.Tax(null!));
    }

    [Fact]
    public void Names_are_the_same_whatever_their_case_and_the_spaces_around_them()
    {
        SettingsNames.Same("Mortgage 2", " mortgage 2 ").ShouldBeTrue();
        SettingsNames.Same("Mortgage 2", "Mortgage  2").ShouldBeFalse();
        SettingsNames.Same("Mortgage", null).ShouldBeFalse();
        SettingsNames.Same(null, null).ShouldBeFalse();
    }

    [Fact]
    public void All_is_kept_for_the_command_line() => (SettingsNames.All, SettingsNames.MaximumLength).ShouldBe(("all", 60));
}
