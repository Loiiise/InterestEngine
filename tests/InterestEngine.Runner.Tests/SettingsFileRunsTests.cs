namespace InterestEngine.Runner.Tests;

// Engines with their settings: one taking what it names (Apply, Resolve), and every combination of engines, tax settings
// and inflation settings a command runs.
public class SettingsFileRunsTests
{
    [Fact]
    public void An_engine_takes_the_shared_settings_and_the_settings_it_names()
    {
        var file = SettingsFiles.Changed();
        var mortgage = file.Engines.Mortgage[1];

        file.Apply(mortgage);

        mortgage.StartYear.ShouldBe(2027);
        (mortgage.Scenarios.IncludeRandomRuns, mortgage.Scenarios.Runs, mortgage.Scenarios.Seed).ShouldBe((true, 300, 9));
        (mortgage.Inflation.Minimum, mortgage.Inflation.Maximum).ShouldBe((0.03m, 0.06m));
        mortgage.Scenarios.Persistence.ShouldBe(0.85m);
        SettingsFiles.Of(mortgage.TaxRules).ShouldBe(SettingsFiles.Of(TaxSystemPresets.Version(Country.Germany, 2025).Rules));
    }

    [Fact]
    public void Without_shared_settings_an_engine_takes_the_defaults()
    {
        var file = SettingsFiles.Changed();
        file.General = null;
        var pension = file.Engines.Pension[0];
        pension.StartYear = 2040;

        file.Apply(pension);

        pension.StartYear.ShouldBe(2026);
        pension.Scenarios.IncludeRandomRuns.ShouldBeFalse();
        (pension.Inflation.Minimum, pension.Inflation.Maximum).ShouldBe((0.03m, 0.06m));
    }

    [Fact]
    public void An_engine_keeps_what_it_has_for_settings_the_file_doesnt_have()
    {
        var file = SettingsFiles.Changed();
        var pension = file.Engines.Pension[0];
        pension.InflationSetting = "Nobody's";
        pension.TaxSetting = null;
        pension.Inflation = Samples.Between(0.01m, 0.02m);
        pension.TaxRules = new TaxSystemData();

        file.Apply(pension);

        (pension.Inflation.Minimum, pension.Inflation.Maximum).ShouldBe((0.01m, 0.02m));
        pension.TaxRules.IncomeTax.ShouldBeEmpty();
        pension.StartYear.ShouldBe(2027);
    }

    [Fact]
    public void Resolving_gives_a_copy_and_leaves_the_engine_alone()
    {
        var file = SettingsFiles.Changed();
        var mortgage = file.Engines.Mortgage[1];
        var before = SettingsFiles.Of(mortgage);

        var resolved = (MortgageSettings)file.Resolve(mortgage);

        resolved.ShouldNotBeSameAs(mortgage);
        resolved.StartYear.ShouldBe(2027);
        resolved.Amount.ShouldBe(250_000m);
        SettingsFiles.Of(mortgage).ShouldBe(before);
    }

    [Fact]
    public void Applying_and_resolving_need_an_engine()
    {
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().Apply(null!));
        Should.Throw<ArgumentNullException>(() => SettingsFiles.Changed().Resolve(null!));
    }

    [Fact]
    public void By_default_every_engine_runs_once_with_its_own_settings()
    {
        var runs = SettingsFiles.Changed().Runs();

        runs.Select(run => (run.Engine, run.Path, run.TaxSetting, run.InflationSetting)).ShouldBe([
            ("Compound interest", "engines.compoundInterest[0]", "My rules", "Dutch history"),
            ("Mortgage", "engines.mortgage[0]", "My rules", "Dutch history"),
            ("Mortgage 2", "engines.mortgage[1]", "Germany 2025", "Sticky high prices"),
            ("Pension", "engines.pension[0]", "Germany 2025", "Sticky high prices"),
            ("Loan", "engines.loan[0]", null, "Sticky high prices"),
            ("Plan", "engines.plan[0]", "My rules", "Dutch history"),
        ]);
    }

    [Fact]
    public void The_examples_make_five_runs() => SettingsFile.Examples().Runs().Count.ShouldBe(5);

    [Fact]
    public void A_run_has_taken_its_settings_and_is_a_copy()
    {
        var file = SettingsFiles.Changed();

        var run = file.Runs(engines: ["Mortgage 2"]).Single();

        run.Settings.ShouldNotBeSameAs(file.Engines.Mortgage[1]);
        SettingsFiles.Of(run.Settings).ShouldBe(file.AsCalculated(file.Engines.Mortgage[1]));
    }

    [Fact]
    public void One_engine_runs_through_every_tax_setting_and_every_inflation_setting()
    {
        var file = SettingsFiles.Changed();

        var runs = file.Runs(["mortgage 2"], [SettingsNames.All], [SettingsNames.All]);

        runs.Select(run => (run.Engine, run.TaxSetting, run.InflationSetting)).ShouldBe([
            ("Mortgage 2", "My rules", "Dutch history"),
            ("Mortgage 2", "My rules", "Sticky high prices"),
            ("Mortgage 2", "Germany 2025", "Dutch history"),
            ("Mortgage 2", "Germany 2025", "Sticky high prices"),
        ]);
        var mine = (MortgageSettings)runs[1].Settings;
        SettingsFiles.Of(mine.TaxRules).ShouldBe(SettingsFiles.Of(SettingsFiles.MyRules().Rules));
        (mine.Inflation.Minimum, mine.Inflation.Maximum).ShouldBe((0.03m, 0.06m));
    }

    [Fact]
    public void Names_pick_settings_in_the_order_given()
    {
        var runs = SettingsFiles.Changed().Runs(["Pension", "Mortgage"], ["Germany 2025", "My rules"], ["Sticky high prices"]);

        runs.Select(run => (run.Engine, run.TaxSetting, run.InflationSetting)).ShouldBe([
            ("Pension", "Germany 2025", "Sticky high prices"),
            ("Pension", "My rules", "Sticky high prices"),
            ("Mortgage", "Germany 2025", "Sticky high prices"),
            ("Mortgage", "My rules", "Sticky high prices"),
        ]);
    }

    [Fact]
    public void An_engine_without_taxes_still_runs_once_for_every_tax_setting()
    {
        var runs = SettingsFiles.Changed().Runs(["Loan"], [SettingsNames.All]);

        runs.Select(run => (run.TaxSetting, run.InflationSetting)).ShouldBe([("My rules", "Sticky high prices"), ("Germany 2025", "Sticky high prices")]);
    }

    [Fact]
    public void The_count_is_engines_times_tax_settings_times_inflation_settings() =>
        SettingsFiles.Changed().Runs(null, [SettingsNames.All], [SettingsNames.All]).Count.ShouldBe(6 * 2 * 2);

    [Fact]
    public void A_run_of_an_engine_without_its_own_settings_names_none_and_keeps_what_it_has()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Pension[0].TaxSetting = null;
        file.Engines.Pension[0].InflationSetting = "Nobody's";
        file.Engines.Pension[0].Inflation = Samples.Between(0.01m, 0.02m);

        var run = file.Runs(["Pension"]).Single();

        (run.TaxSetting, run.InflationSetting).ShouldBe((null, null));
        (run.Settings.Inflation.Minimum, run.Settings.Inflation.Maximum).ShouldBe((0.01m, 0.02m));
        file.Runs(["Pension"], ["Germany 2025"], ["Dutch history"]).Single().InflationSetting.ShouldBe("Dutch history");
    }

    [Fact]
    public void Names_that_arent_in_the_file_are_refused()
    {
        var file = SettingsFiles.Changed();

        Should.Throw<ArgumentException>(() => file.Runs(["Mortgage 3"]));
        Should.Throw<ArgumentException>(() => file.Runs(null, ["Germny"]));
        Should.Throw<ArgumentException>(() => file.Runs(null, null, ["Dutch history", "High prices"]));
    }

    [Fact]
    public void All_is_every_engine_too() =>
        SettingsFiles.Changed().Runs([SettingsNames.All]).Select(run => run.Engine).ShouldBe(SettingsFiles.Changed().Engines.All.Select(engine => engine.Name));

    [Fact]
    public void Running_changes_nothing_in_the_file()
    {
        var file = SettingsFiles.Changed();
        var before = file.ToJson();

        file.Runs(null, [SettingsNames.All], [SettingsNames.All]);

        file.ToJson().ShouldBe(before);
    }
}
