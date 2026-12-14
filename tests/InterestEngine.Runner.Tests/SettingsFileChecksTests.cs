namespace InterestEngine.Runner.Tests;

// Checking a file as a whole: its shared settings, the names of its items, its settings, and the settings each engine
// names, every issue at its place in the file.
public class SettingsFileChecksTests
{
    [Fact]
    public void The_examples_and_a_changed_file_have_no_issues()
    {
        SettingsFile.Examples().Check().ShouldBeEmpty();
        SettingsFiles.Changed().Check().ShouldBeEmpty();
        new SettingsFile().Check().ShouldBeEmpty();
    }

    [Fact]
    public void The_shared_settings_are_checked_under_general()
    {
        var file = SettingsFiles.Changed();
        file.General!.StartYear = 1;
        file.General.History.FromYear = 1998;

        file.Check().ShouldBe([
            new SettingsIssue("general.startYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear),
            new SettingsIssue("general.history.fromYear", IssueKind.MustBeAtLeast, 1999m),
        ]);
    }

    [Fact]
    public void Every_setting_is_checked_at_its_place_in_its_list()
    {
        var file = SettingsFiles.Changed();
        file.InflationSettings[1].Inflation = Samples.Between(0.05m, 0.01m);
        file.TaxSettings[0].Rules.IncomeTax[0].Brackets[1].Rate = 1.5m;
        file.TaxSettings[1].BasedOn = TaxChoice.Of(Country.Germany, 1990);

        file.Check().ShouldBe([
            new SettingsIssue("inflationSettings[1].inflation", IssueKind.MaximumBelowMinimum),
            new SettingsIssue("taxSettings[0].rules.incomeTax[0].brackets[1].rate", IssueKind.MustBeAtMost, 1m),
            new SettingsIssue("taxSettings[1].basedOn.year", IssueKind.MustBeAtLeast, TaxSystemPresets.Years(Country.Germany)[0]),
        ]);
    }

    [Fact]
    public void Names_are_needed_short_enough_and_not_all()
    {
        var file = SettingsFiles.Changed();
        file.InflationSettings.Add(new InflationSetting { Name = " " });
        file.TaxSettings.Add(new TaxSetting { Name = new string('x', 61) });
        file.Engines.Loan[0].Name = "ALL";

        file.Check().ShouldBe([
            new SettingsIssue("inflationSettings[2].name", IssueKind.Required),
            new SettingsIssue("taxSettings[2].name", IssueKind.MustBeAtMost, 60m),
            new SettingsIssue("engines.loan[0].name", IssueKind.Reserved),
        ]);
    }

    [Fact]
    public void A_name_given_twice_in_a_list_is_reported_where_it_comes_again()
    {
        var file = SettingsFiles.Changed();
        file.InflationSettings[1].Name = " dutch HISTORY";
        file.TaxSettings[1].Name = "Dutch history";

        file.Check().ShouldContain(new SettingsIssue("inflationSettings[1].name", IssueKind.Duplicate));
        file.Check().ShouldNotContain(issue => issue.Field.StartsWith("taxSettings"));
    }

    [Fact]
    public void An_engines_name_is_unique_across_every_kind()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Plan[0].Name = "pension";

        file.Check().ShouldBe([new SettingsIssue("engines.plan[0].name", IssueKind.Duplicate)]);
    }

    [Fact]
    public void A_taxed_engine_needs_a_tax_setting_the_file_has()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Mortgage[0].Taxed = true;
        file.Engines.Mortgage[0].TaxSetting = null;
        file.Engines.CompoundInterest[0].Taxed = true;
        file.Engines.CompoundInterest[0].TaxSetting = "Germny";

        file.Check().ShouldBe([
            new SettingsIssue("engines.compoundInterest[0].taxSetting", IssueKind.UnknownReference),
            new SettingsIssue("engines.mortgage[0].taxSetting", IssueKind.Required),
        ]);
    }

    [Fact]
    public void An_untaxed_engine_may_name_no_tax_setting_or_one_the_file_doesnt_have()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Mortgage[0].Taxed = false;
        file.Engines.Mortgage[0].TaxSetting = null;
        file.Engines.Pension[0].Taxed = false;
        file.Engines.Pension[0].TaxSetting = "Germny";

        file.Check().ShouldBeEmpty();
    }

    [Fact]
    public void Every_engine_needs_an_inflation_setting_the_file_has()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Loan[0].InflationSetting = null;
        file.Engines.Plan[0].InflationSetting = " ";
        file.Engines.Pension[0].InflationSetting = "Hgh prices";

        file.Check().ShouldBe([
            new SettingsIssue("engines.pension[0].inflationSetting", IssueKind.UnknownReference),
            new SettingsIssue("engines.loan[0].inflationSetting", IssueKind.Required),
            new SettingsIssue("engines.plan[0].inflationSetting", IssueKind.Required),
        ]);
    }

    [Fact]
    public void Settings_are_found_whatever_the_case_of_the_name_an_engine_gives()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Pension[0].InflationSetting = " STICKY high prices";
        file.Engines.Pension[0].TaxSetting = "germany 2025";

        file.Check().ShouldBeEmpty();
    }

    [Fact]
    public void The_engines_own_values_are_left_to_each_run()
    {
        var file = SettingsFiles.Changed();
        file.Engines.Loan[0].TermInMonths = -5;

        file.Check().ShouldBeEmpty();
    }

    [Fact]
    public void Every_item_has_its_place_in_the_file()
    {
        var file = SettingsFiles.Changed();

        file.PathOf(SettingsItem.General).ShouldBe("general");
        file.PathOf(SettingsItem.Inflation("sticky high prices")).ShouldBe("inflationSettings[1]");
        file.PathOf(SettingsItem.Tax("My rules")).ShouldBe("taxSettings[0]");
        file.PathOf(SettingsItem.Engine(EngineKind.Mortgage, "Mortgage 2")).ShouldBe("engines.mortgage[1]");
        file.PathOf(SettingsItem.Engine(EngineKind.CompoundInterest, "Compound interest")).ShouldBe("engines.compoundInterest[0]");
        Should.Throw<ArgumentException>(() => file.PathOf(SettingsItem.Tax("Nobody's")));
        Should.Throw<ArgumentException>(() => new SettingsFile().PathOf(SettingsItem.General));
    }
}
