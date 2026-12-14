using InterestEngine.Data;

namespace InterestEngine.ConsoleApp.Tests;

// from-settings and the settings flags (--engine-settings, --tax-settings, --inflation-settings): which runs a command
// makes from a settings file with several engines, tax settings and inflation settings, in which order, with which
// values, and what it refuses or warns about before anything runs.
public class FromSettingsTests : IDisposable
{
    private const string File = SettingsFiles.Name;

    private readonly TestConsole _console = new();

    public FromSettingsTests() => _console.Write(File, SettingsFiles.Six().ToJson());

    public void Dispose() => _console.Dispose();

    private static List<string> Runs(RunSet set) => SettingsFiles.Runs(set);

    [Fact]
    public void From_settings_runs_every_engine_with_its_own_settings() =>
        Runs(_console.RunsOf("from-settings", File)).ShouldBe(
        [
            "Compound interest | Netherlands (newest) | Dutch history",
            "Mortgage | Netherlands (newest) | Dutch history",
            "Mortgage 2 | Germany 2025 | Sticky high prices",
            "Pension | Netherlands (newest) | Dutch history",
            "Loan |  | Dutch history",
            "Plan | Netherlands (newest) | Dutch history",
        ]);

    [Fact]
    public void The_runs_are_numbered_from_1() =>
        _console.RunsOf("from-settings", File).Runs.Select(run => run.Number).ShouldBe([1, 2, 3, 4, 5, 6]);

    [Fact]
    public void A_run_holds_its_engine_with_the_settings_it_takes()
    {
        var file = SettingsFiles.Six();

        var run = _console.RunsOf("from-settings", File, "--engine-settings", "Mortgage 2").Runs.Single();

        run.Settings.ShouldBeSettings(file.Resolve(file.Engines.Find("Mortgage 2")!));
        ((MortgageSettings)run.Settings).Amount.ShouldBe(250_000m);
    }

    [Fact]
    public void The_runs_go_engine_by_engine_then_tax_setting_then_inflation_setting() =>
        Runs(_console.RunsOf("from-settings", File, "--engine-settings", "Mortgage 2", "--tax-settings", "all", "--inflation-settings", "all")).ShouldBe(
        [
            "Mortgage 2 | Netherlands (newest) | Dutch history",
            "Mortgage 2 | Netherlands (newest) | Sticky high prices",
            "Mortgage 2 | Germany 2025 | Dutch history",
            "Mortgage 2 | Germany 2025 | Sticky high prices",
            "Mortgage 2 | Belgium 2026 | Dutch history",
            "Mortgage 2 | Belgium 2026 | Sticky high prices",
        ]);

    [Fact]
    public void A_run_takes_the_settings_the_flags_pick()
    {
        var run = _console.RunsOf(
            "from-settings", File, "--engine-settings", "Mortgage", "--tax-settings", "Belgium 2026", "--inflation-settings", "Sticky high prices").Runs.Single();

        var mortgage = run.Settings.ShouldBeOfType<MortgageSettings>();
        mortgage.TaxSetting.ShouldBe("Belgium 2026");
        mortgage.InflationSetting.ShouldBe("Sticky high prices");
        mortgage.TaxRules.ShouldBeRules(Expected.Rules(Country.Belgium, 2026));
        mortgage.Inflation.Minimum.ShouldBe(0.03m);
        mortgage.Inflation.Maximum.ShouldBe(0.06m);
    }

    [Fact]
    public void Names_run_in_the_order_they_are_given() =>
        Runs(_console.RunsOf("from-settings", File, "--engine-settings", "Pension", "Mortgage", "--tax-settings", "Germany 2025", "Netherlands (newest)")).ShouldBe(
        [
            "Pension | Germany 2025 | Dutch history",
            "Pension | Netherlands (newest) | Dutch history",
            "Mortgage | Germany 2025 | Dutch history",
            "Mortgage | Netherlands (newest) | Dutch history",
        ]);

    [Fact]
    public void A_name_matches_whatever_its_case_and_the_spaces_around_it() =>
        Runs(_console.RunsOf("from-settings", File, "--engine-settings", " mortgage 2 ")).ShouldBe(["Mortgage 2 | Germany 2025 | Sticky high prices"]);

    [Fact]
    public void From_settings_takes_the_file_by_its_flag_too() =>
        Runs(_console.RunsOf("from-settings", "-s", File)).ShouldBe(Runs(_console.RunsOf("from-settings", File)));

    [Fact]
    public void From_settings_with_the_example_runs_the_websites_engines() =>
        Runs(_console.RunsOf("from-settings", "--example")).ShouldBe(
        [
            "Compound interest | Netherlands (newest) | Dutch history",
            "Mortgage | Netherlands (newest) | Dutch history",
            "Pension | Netherlands (newest) | Dutch history",
            "Loan |  | Dutch history",
            "Plan | Netherlands (newest) | Dutch history",
        ]);

    [Fact]
    public void An_engine_command_runs_the_first_of_its_kind_and_says_so_when_there_are_more()
    {
        var set = _console.RunsOf("mortgage", "-s", File);

        Runs(set).ShouldBe(["Mortgage | Netherlands (newest) | Dutch history"]);
        set.Warnings.ShouldContain(
            "my-settings.json has 2 mortgages; this runs the first, 'Mortgage'. --engine-settings picks another, and " +
            "--engine-settings all runs both.");
    }

    [Fact]
    public void An_engine_command_on_the_only_one_of_its_kind_says_nothing_about_it() =>
        _console.RunsOf("pension", "-s", File).Warnings.ShouldBeEmpty();

    [Fact]
    public void An_engine_command_picks_its_kind_by_name_or_takes_every_one()
    {
        Runs(_console.RunsOf("mortgage", "-s", File, "--engine-settings", "Mortgage 2")).ShouldBe(["Mortgage 2 | Germany 2025 | Sticky high prices"]);
        Runs(_console.RunsOf("mortgage", "-s", File, "--engine-settings", "all")).ShouldBe(
        [
            "Mortgage | Netherlands (newest) | Dutch history",
            "Mortgage 2 | Germany 2025 | Sticky high prices",
        ]);
        _console.RunsOf("mortgage", "-s", File, "--engine-settings", "all", "--tax-settings", "all").Runs.Count.ShouldBe(6);
    }

    [Fact]
    public void An_engine_commands_values_and_flags_change_every_run() =>
        _console.RunsOf("mortgage", "-s", File, "--engine-settings", "all", "--amount", "300000", "--fixed-period", "5y").Runs
            .Select(run => ((MortgageSettings)run.Settings).Amount).ShouldBe([300_000m, 300_000m]);

    [Fact]
    public void The_example_takes_the_settings_flags_too() =>
        Runs(_console.RunsOf("savings", "--example", "--engine-settings", "all", "--inflation-settings", "all")).ShouldBe(
            ["Compound interest | Netherlands (newest) | Dutch history"]);

    [Fact]
    public void A_flag_every_engine_takes_changes_every_run()
    {
        var set = _console.RunsOf("from-settings", File, "--engine-settings", "Mortgage 2", "Loan", "--start-year", "2030", "--inflation", "1%..3%");

        set.Runs.Select(run => run.Settings.StartYear).ShouldBe([2030, 2030]);
        ((MortgageSettings)set.Runs[0].Settings).Inflation.ShouldBeEquivalentTo(Expected.Range(0.01m, 0.03m));
    }

    [Fact]
    public void A_flag_wins_over_a_setting_picked_by_name_and_says_when_runs_come_out_the_same()
    {
        var set = _console.RunsOf("from-settings", File, "--engine-settings", "Mortgage 2", "--inflation-settings", "all", "--inflation", "1%..3%");

        set.Runs.Select(run => run.Settings.Inflation.Minimum).ShouldBe([0.01m, 0.01m]);
        set.Warnings.ShouldContain("--inflation 1%..3% gives every run the same inflation, so the runs of the 2 inflation settings come out the same.");
    }

    [Fact]
    public void Tax_gives_every_run_the_same_rules_and_says_so()
    {
        var set = _console.RunsOf("from-settings", File, "--engine-settings", "Mortgage 2", "--tax-settings", "all", "--tax", "nl");

        foreach (var run in set.Runs)
        {
            ((MortgageSettings)run.Settings).TaxRules.ShouldBeRules(Expected.Rules(Country.Netherlands));
        }

        set.Warnings.ShouldContain("--tax nl gives every run the same rules, so the runs of the 3 tax settings come out the same.");
    }

    [Fact]
    public void An_engine_without_taxes_under_several_tax_settings_is_said_to_come_out_the_same()
    {
        var set = _console.RunsOf("from-settings", File, "--engine-settings", "Loan", "--tax-settings", "all");

        Runs(set).ShouldBe(
        [
            "Loan | Netherlands (newest) | Dutch history",
            "Loan | Germany 2025 | Dutch history",
            "Loan | Belgium 2026 | Dutch history",
        ]);
        set.Warnings.ShouldContain("Loan isn't taxed, so its 3 runs with different tax settings come out the same.");
    }

    [Fact]
    public void A_name_given_twice_runs_once_and_is_warned_about()
    {
        var set = _console.RunsOf("from-settings", File, "--engine-settings", "Loan", "loan");

        Runs(set).ShouldBe(["Loan |  | Dutch history"]);
        set.Warnings.ShouldContain("--engine-settings names 'Loan' twice: it runs once.");
    }

    [Fact]
    public void A_flag_that_doesnt_count_in_some_runs_is_warned_about_with_those_runs()
    {
        var set = _console.RunsOf("from-settings", File, "--engine-settings", "Pension", "Loan", "--yearly");

        set.Runs.Count.ShouldBe(2);
        set.Warnings.ShouldContain("--yearly doesn't count in run 1 (Pension), which runs without it.");
    }

    [Fact]
    public void A_flag_that_counts_in_no_run_is_refused() =>
        _console.RunsRefusal("from-settings", File, "--engine-settings", "Pension", "--yearly").ShouldBe(
            "--yearly has nothing to add up: the pension counts in years, so every row is a year already. Leave --yearly out.");

    [Fact]
    public void An_engines_own_flag_is_refused_with_a_command_that_takes_it() =>
        _console.RunsRefusal("from-settings", File, "--rate", "4%").ShouldBe(
            "--rate is a flag of the loan and the mortgage, and from-settings runs every kind. Run one engine with it, like " +
            "interestengine mortgage -s my-settings.json --engine-settings Mortgage --rate 4%.");

    [Fact]
    public void An_engines_value_is_refused_by_from_settings_too() =>
        _console.RunsRefusal("from-settings", File, "--amount", "300000").ShouldStartWith(
            "--amount is a flag of the loan and the mortgage, and from-settings runs every kind.");

    [Fact]
    public void An_engine_of_another_kind_is_refused_on_an_engine_command() =>
        _console.RunsRefusal("mortgage", "-s", File, "--engine-settings", "Pension").ShouldBe(
            "'Pension' is a pension, not a mortgage: run it with interestengine pension, or with from-settings.");

    [Theory]
    [InlineData("--engine-settings", "--engine-settings picks from a settings file: add --settings <file>.")]
    [InlineData("--tax-settings", "--tax-settings picks from a settings file: add --settings <file>, or name rules with --tax.")]
    [InlineData("--inflation-settings", "--inflation-settings picks from a settings file: add --settings <file>, or give a rate with --inflation.")]
    public void The_settings_flags_need_a_file(string flag, string refusal) =>
        _console.RunsRefusal("mortgage", "350000", "4%", flag, "all").ShouldBe(refusal);

    [Fact]
    public void All_and_names_dont_go_together() =>
        _console.RunsRefusal("from-settings", File, "--engine-settings", "all", "Mortgage").ShouldBe("--engine-settings takes all or names, not both.");

    [Fact]
    public void An_unknown_name_is_refused_with_the_closest_and_every_name_the_file_has() =>
        _console.RunsRefusal("from-settings", File, "--tax-settings", "Germny").ShouldBe(
            "my-settings.json has no tax setting 'Germny'. Did you mean 'Germany 2025'? It has Netherlands (newest), Germany 2025 " +
            "and Belgium 2026.");

    [Fact]
    public void An_unknown_inflation_setting_is_refused_with_every_one_the_file_has() =>
        _console.RunsRefusal("from-settings", File, "--inflation-settings", "Low").ShouldBe(
            "my-settings.json has no inflation setting 'Low'. It has Dutch history and Sticky high prices.");

    [Fact]
    public void An_unknown_engine_is_refused_with_every_engine_the_file_has() =>
        _console.RunsRefusal("from-settings", File, "--engine-settings", "Car").ShouldBe(
            "my-settings.json has no engine 'Car'. It has Compound interest, Mortgage, Mortgage 2, Pension, Loan and Plan.");

    [Fact]
    public void From_settings_needs_a_file_or_the_example() =>
        _console.RunsRefusal("from-settings").ShouldBe(
            "from-settings needs <settings file or link>: interestengine from-settings <settings file or link>. " +
            "Or start from the website's examples with --example.");

    [Fact]
    public void From_settings_takes_one_file() =>
        _console.RunsRefusal("from-settings", File, "other.json").ShouldContain("value too many");

    [Fact]
    public void A_file_and_the_example_dont_go_together() =>
        _console.RunsRefusal("from-settings", File, "--example").ShouldBe(
            "A settings file and --example both say where the settings start: give one of them.");

    [Fact]
    public void An_unknown_flag_is_refused_with_a_suggestion() =>
        _console.RunsRefusal("from-settings", File, "--tax-setting", "all").ShouldContain("Did you mean '--tax-settings'?");

    [Fact]
    public void Standard_output_takes_one_run()
    {
        _console.RunsRefusal("from-settings", File, "-o", "-").ShouldBe(
            "-o - writes one table, and this command makes 6 runs: pick one with --engine-settings, or write files with -o <folder>.");
        _console.RunsOf("from-settings", File, "--engine-settings", "Loan", "-o", "-").Runs.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_file_that_cant_be_read_is_refused_by_from_settings_too()
    {
        var result = await _console.RunAsync("from-settings", "missing.json");

        result.ExitCode.ShouldBe(ExitCodes.Files);
        result.Error.ShouldContain("The settings file 'missing.json' isn't there.");
    }

    [Fact]
    public async Task An_engine_that_cant_be_read_is_refused_when_it_would_run()
    {
        var json = SettingsFiles.Six().ToJson().Replace("\"amount\": 250000", "\"amount\": \"lots\"", StringComparison.Ordinal);
        _console.Write("damaged.json", json);

        var refused = await _console.RunAsync("from-settings", "damaged.json", "--no-tables");
        var others = await _console.RunAsync("from-settings", "damaged.json", "--engine-settings", "Loan", "--no-tables");

        refused.ExitCode.ShouldBe(ExitCodes.Files);
        refused.Error.ShouldContain("The mortgage 'Mortgage 2' in 'damaged.json' can't be read");
        others.ExitCode.ShouldBe(ExitCodes.Done);
    }

    [Fact]
    public async Task A_taxed_engine_without_a_tax_setting_is_refused_before_anything_runs()
    {
        var file = SettingsFiles.Six();
        ((MortgageSettings)file.Engines.Find("Mortgage")!).TaxSetting = null;
        _console.Write("missing.json", file.ToJson());
        var started = 0;
        _console.CalculationStarting = () => started++;

        var result = await _console.RunAsync("from-settings", "missing.json", "--engine-settings", "Loan", "Mortgage");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain(
            "engines.mortgage[0].taxSetting: 'Mortgage' is taxed but names no tax setting. Name one in the file, or pick one " +
            "with --tax-settings or --tax.");
        started.ShouldBe(0);
        _console.Files().ShouldBe(["missing.json", File]);
    }

    [Fact]
    public async Task A_taxed_engine_naming_a_tax_setting_the_file_doesnt_have_is_refused()
    {
        var file = SettingsFiles.Six();
        ((MortgageSettings)file.Engines.Find("Mortgage")!).TaxSetting = "Gone";
        _console.Write("unknown.json", file.ToJson());

        var result = await _console.RunAsync("mortgage", "-s", "unknown.json");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain(
            "engines.mortgage[0].taxSetting: 'Mortgage' names the tax setting 'Gone', which unknown.json doesn't have. Name one " +
            "it has, or pick one with --tax-settings or --tax.");
    }

    [Theory]
    [InlineData("--tax-settings", "Germany 2025")]
    [InlineData("--tax", "de:2025")]
    public async Task A_flag_gives_a_taxed_engine_without_a_tax_setting_its_rules(string flag, string value)
    {
        var file = SettingsFiles.Six();
        ((MortgageSettings)file.Engines.Find("Mortgage")!).TaxSetting = null;
        _console.Write("missing.json", file.ToJson());

        var result = await _console.RunAsync("mortgage", "-s", "missing.json", flag, value, "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        ((MortgageSettings)_console.RunsOf("mortgage", "-s", "missing.json", flag, value).Runs.Single().Settings).TaxRules
            .ShouldBeRules(Expected.Rules(Country.Germany, 2025));
    }

    [Fact]
    public async Task An_untaxed_engine_without_a_tax_setting_runs()
    {
        var file = SettingsFiles.Six();
        var pot = (CompoundInterestSettings)file.Engines.Find("Compound interest")!;
        pot.Taxed = false;
        pot.TaxSetting = null;
        _console.Write("untaxed.json", file.ToJson());

        var result = await _console.RunAsync("savings", "-s", "untaxed.json", "--no-tables");

        result.ExitCode.ShouldBe(ExitCodes.Done);
    }

    [Fact]
    public async Task An_engine_without_an_inflation_setting_is_refused_unless_a_flag_gives_one()
    {
        var file = SettingsFiles.Six();
        file.Engines.Find("Loan")!.InflationSetting = null;
        _console.Write("missing.json", file.ToJson());

        var refused = await _console.RunAsync("loan", "-s", "missing.json", "--no-tables");
        var byRate = await _console.RunAsync("loan", "-s", "missing.json", "--inflation", "2%", "--no-tables");
        var byName = await _console.RunAsync("loan", "-s", "missing.json", "--inflation-settings", "Dutch history", "--no-tables");

        refused.ExitCode.ShouldBe(ExitCodes.Settings);
        refused.Error.ShouldContain(
            "engines.loan[0].inflationSetting: 'Loan' names no inflation setting. Name one in the file, or pick one with " +
            "--inflation-settings or --inflation.");
        byRate.ExitCode.ShouldBe(ExitCodes.Done);
        byName.ExitCode.ShouldBe(ExitCodes.Done);
    }
}
