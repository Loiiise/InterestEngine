namespace InterestEngine.Runner.Tests;

// The engines of a settings file: a list per kind, and the items and parts they make.
public class EngineListsTests
{
    [Fact]
    public void Every_engine_is_listed_kind_by_kind_in_the_order_of_its_list()
    {
        var lists = Lists();

        lists.All.Select(engine => engine.Name).ShouldBe(["Pot", "Mortgage", "Mortgage 2", "Loan", "Plan"]);
        lists.Of(EngineKind.Mortgage).Select(engine => engine.Name).ShouldBe(["Mortgage", "Mortgage 2"]);
        lists.Of(EngineKind.Pension).ShouldBeEmpty();
        new EngineLists().All.ShouldBeEmpty();
    }

    [Fact]
    public void An_engine_is_found_by_its_name_whatever_its_kind()
    {
        var lists = Lists();

        lists.Find(" mortgage 2")!.ShouldBeSameAs(lists.Mortgage[1]);
        lists.Find("pot")!.ShouldBeSameAs(lists.CompoundInterest[0]);
        lists.Find("Pension").ShouldBeNull();
        lists.Find(null).ShouldBeNull();
    }

    [Theory]
    [InlineData(EngineKind.CompoundInterest, SettingsPart.CompoundInterest)]
    [InlineData(EngineKind.Mortgage, SettingsPart.Mortgage)]
    [InlineData(EngineKind.Pension, SettingsPart.Pension)]
    [InlineData(EngineKind.Loan, SettingsPart.Loan)]
    [InlineData(EngineKind.Plan, SettingsPart.Plan)]
    public void Every_kind_of_engine_has_a_part(EngineKind kind, SettingsPart part)
    {
        SettingsParts.Of(kind).ShouldBe(part);
        SettingsParts.EngineOf(part).ShouldBe(kind);
    }

    [Fact]
    public void The_other_parts_hold_no_engines()
    {
        SettingsParts.EngineOf(SettingsPart.General).ShouldBeNull();
        SettingsParts.EngineOf(SettingsPart.InflationSettings).ShouldBeNull();
        SettingsParts.EngineOf(SettingsPart.TaxSettings).ShouldBeNull();
    }

    [Fact]
    public void An_item_names_its_part_and_its_name()
    {
        SettingsItem.General.ShouldBe(new SettingsItem(SettingsPart.General, null));
        SettingsItem.Inflation("Dutch history").ShouldBe(new SettingsItem(SettingsPart.InflationSettings, "Dutch history"));
        SettingsItem.Tax("Germany 2025").ShouldBe(new SettingsItem(SettingsPart.TaxSettings, "Germany 2025"));
        SettingsItem.Engine(EngineKind.Plan, "Plan").ShouldBe(new SettingsItem(SettingsPart.Plan, "Plan"));
        SettingsItem.Engine(new LoanSettings { Name = "Car" }).ShouldBe(new SettingsItem(SettingsPart.Loan, "Car"));
    }

    private static EngineLists Lists() => new()
    {
        CompoundInterest = [new() { Name = "Pot" }],
        Mortgage = [new(), new() { Name = "Mortgage 2" }],
        Loan = [new()],
        Plan = [new()],
    };
}
