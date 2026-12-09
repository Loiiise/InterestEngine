using InterestEngine.Data;

namespace InterestEngine.ConsoleApp.Tests;

// The plan: from a settings file or link, by position or by --settings, or from the website's example; its own flags
// (--years, --starting-cash, --tax) and every engine's; and what it doesn't take.
public class PlanCommandTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    /// <summary>A file with the Settings page and the plan, the plan's years changed from the website's example.</summary>
    private static SettingsFile PlanFile()
    {
        var file = SettingsFile.Examples().Only([SettingsPart.SettingsPage, SettingsPart.Plan]);
        file.Plan!.Years = 25;
        file.Plan.StartingCash = 2_500m;
        return file;
    }

    private static PlanSettings Imported(SettingsFile file)
    {
        var here = file.ImportInto(SettingsFile.Examples(), [SettingsPart.SettingsPage, SettingsPart.Plan]);
        var plan = here.Plan!;
        here.General!.ApplyTo(plan);
        return plan;
    }

    [Fact]
    public void The_example_is_the_websites_example_plan_with_its_shared_settings() =>
        _console.SettingsOf("plan", "--example").ShouldBeSettings(Expected.Example(PlanSettings.Example()));

    [Fact]
    public void A_file_by_position_gives_its_plan()
    {
        var file = PlanFile();
        _console.Write("my-plan.json", file.ToJson());

        var plan = _console.SettingsOf<PlanSettings>("plan", "my-plan.json");

        plan.ShouldBeSettings(Imported(file));
        plan.Years.ShouldBe(25);
    }

    [Fact]
    public void The_file_can_be_named_by_its_flag()
    {
        _console.Write("my-plan.json", PlanFile().ToJson());

        _console.SettingsOf("plan", "--settings", "my-plan.json").ShouldBeSettings(_console.SettingsOf("plan", "my-plan.json"));
    }

    [Fact]
    public void A_share_link_gives_its_plan()
    {
        var file = PlanFile();

        _console.SettingsOf("plan", "https://example.org/plan#settings=" + file.ToLinkData()).ShouldBeSettings(Imported(file));
    }

    [Fact]
    public void A_plan_needs_a_file_or_the_example() =>
        _console.Refusal("plan").ShouldBe(
            "plan needs <settings file or link>: interestengine plan <settings file or link>. " +
            "Or start from the website's example with --example.");

    [Fact]
    public void Two_files_are_one_too_many()
    {
        _console.Write("my-plan.json", PlanFile().ToJson());

        _console.Refusal("plan", "my-plan.json", "--settings", "my-plan.json").ShouldContain("value too many");
    }

    [Fact]
    public void Its_own_flags_change_the_years_the_cash_and_the_taxes()
    {
        var plan = _console.SettingsOf<PlanSettings>("plan", "--example", "--years", "30", "--starting-cash", "5000", "--tax", "nl:2025");

        var expected = Expected.Example(PlanSettings.Example());
        expected.Years = 30;
        expected.StartingCash = 5_000m;
        expected.TaxRules = Expected.Rules(Country.Netherlands, 2025);
        plan.ShouldBeSettings(expected);
    }

    [Fact]
    public void Tax_none_takes_the_taxes_off()
    {
        // The example's net salary and contribution need taxes, so --tax none runs it on rules that tax nothing.
        var plan = _console.SettingsOf<PlanSettings>("plan", "--example", "--tax", "none");

        plan.Taxed.ShouldBeTrue();
        plan.TaxRules.IncomeTax.ShouldBeEmpty();
        plan.TaxRules.Savings.ShouldBeEmpty();
        plan.TaxRules.Investments.ShouldBeEmpty();
    }

    [Fact]
    public void Every_engines_flags_change_the_plan_too()
    {
        var plan = _console.SettingsOf<PlanSettings>(
            "plan", "--example", "--inflation", "1%..3%", "--start-year", "2030", "--runs", "300", "--seed", "9", "--movement", "independent");

        plan.Inflation.ShouldBeSettingOf(Expected.Range(0.01m, 0.03m));
        plan.StartYear.ShouldBe(2030);
        plan.Scenarios.IncludeRandomRuns.ShouldBeTrue();
        plan.Scenarios.Runs.ShouldBe(300);
        plan.Scenarios.Seed.ShouldBe(9);
        plan.Scenarios.Movement.ShouldBe(MovementKind.Independent);
    }

    [Fact]
    public void A_flag_of_a_calculator_isnt_a_flag_of_the_plan() =>
        _console.Refusal("plan", "--example", "--contribution", "100").ShouldContain("--contribution isn't a flag of plan");

    [Fact]
    public void The_years_must_be_a_whole_number() =>
        _console.Refusal("plan", "--example", "--years", "2.5").ShouldContain("--years");
}

internal static class RateSettingAssertions
{
    /// <summary>Asserts that a rate setting has the same minimum and maximum.</summary>
    public static void ShouldBeSettingOf(this RateSetting actual, RateSetting expected)
    {
        actual.Minimum.ShouldBe(expected.Minimum);
        actual.Maximum.ShouldBe(expected.Maximum);
    }
}
