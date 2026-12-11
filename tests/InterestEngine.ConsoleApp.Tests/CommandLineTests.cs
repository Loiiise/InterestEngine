namespace InterestEngine.ConsoleApp.Tests;

// How words become a command: a flag's value after a space or '=', short flags, '--', negative numbers, values by position
// or by their flags, flags given twice, flags that can repeat and lists up to the next flag; unknown engines and flags with
// a suggestion; help and the version wherever they're asked.
public class CommandLineTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    [Fact]
    public void A_flag_takes_its_value_after_a_space_or_an_equals_sign()
    {
        var spaced = _console.SettingsOf("savings", "10000", "5%", "30", "--contribution", "200");
        var joined = _console.SettingsOf("savings", "10000", "5%", "30", "--contribution=200");

        joined.ShouldBeSettings(spaced);
        ((CompoundInterestSettings)joined).Contribution.ShouldBe(200m);
    }

    [Fact]
    public void Savings_is_another_name_for_compound_interest() =>
        _console.SettingsOf("savings", "10000", "5%", "30").ShouldBeSettings(_console.SettingsOf("compound-interest", "10000", "5%", "30"));

    [Fact]
    public void The_values_can_be_named_by_their_flags()
    {
        _console.SettingsOf("savings", "--starting-amount", "10000", "--return", "5%", "--years", "30")
            .ShouldBeSettings(_console.SettingsOf("savings", "10000", "5%", "30"));
        _console.SettingsOf("loan", "--amount", "15000", "--rate", "7.9%", "--term", "5")
            .ShouldBeSettings(_console.SettingsOf("loan", "15000", "7.9%", "5"));
        _console.SettingsOf("mortgage", "--amount", "350000", "--rate", "4%")
            .ShouldBeSettings(_console.SettingsOf("mortgage", "350000", "4%"));
        _console.SettingsOf("pension", "--contribution", "5000", "--return", "5%", "--saving-years", "25", "--payout-years", "20")
            .ShouldBeSettings(_console.SettingsOf("pension", "5000", "5%", "25", "20"));
    }

    [Fact]
    public void Values_by_position_fill_the_ones_no_flag_gave_in_their_order() =>
        _console.SettingsOf("loan", "--rate", "7.9%", "15000", "5").ShouldBeSettings(_console.SettingsOf("loan", "15000", "7.9%", "5"));

    [Fact]
    public void Flags_and_values_can_come_in_any_order() =>
        _console.SettingsOf("savings", "--contribution", "200", "10000", "5%", "30")
            .ShouldBeSettings(_console.SettingsOf("savings", "10000", "5%", "30", "--contribution", "200"));

    [Fact]
    public void A_word_starting_with_a_dash_and_a_digit_is_a_value()
    {
        _console.SettingsOf<CompoundInterestSettings>("savings", "100000", "3%", "30", "--contribution", "-500").Contribution.ShouldBe(-500m);
        _console.SettingsOf<CompoundInterestSettings>("savings", "10000", "-1%", "30").Return.Minimum.ShouldBe(-0.01m);
        _console.SettingsOf<CompoundInterestSettings>("savings", "100000", "3%", "30", "--contribution", "-5_00").Contribution.ShouldBe(-500m);
    }

    [Fact]
    public void An_underscore_between_digits_changes_nothing()
    {
        _console.SettingsOf("savings", "10_000", "5%", "3_0", "--contribution", "2_00", "--inflation", "1%..3%", "--runs", "1_000")
            .ShouldBeSettings(_console.SettingsOf("savings", "10000", "5%", "30", "--contribution", "200", "--inflation", "1%..3%", "--runs", "1000"));
        _console.SettingsOf("loan", "15_000", "7.9%", "6_0m", "--payment=3_00")
            .ShouldBeSettings(_console.SettingsOf("loan", "15000", "7.9%", "60m", "--payment=300"));
        _console.SettingsOf("mortgage", "350_000", "4%", "--tax", "nl:2_025", "--income", "amount=65_000,from=2_030", "--home-value", "400_000")
            .ShouldBeSettings(_console.SettingsOf("mortgage", "350000", "4%", "--tax", "nl:2025", "--income", "amount=65000,from=2030", "--home-value", "400000"));
        _console.SettingsOf("pension", "5_000", "2%..8%", "2_5", "2_0", "--tax", "nl", "--salary", "60_000")
            .ShouldBeSettings(_console.SettingsOf("pension", "5000", "2%..8%", "25", "20", "--tax", "nl", "--salary", "60000"));
    }

    [Fact]
    public async Task A_misplaced_underscore_is_refused_with_usage_exit_code()
    {
        var result = await _console.RunAsync("savings", "10000_", "5%", "30");

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("'10000_' isn't an amount");
        result.Error.ShouldContain("350_000");
    }

    [Fact]
    public void A_double_dash_ends_the_flags()
    {
        _console.SettingsOf("loan", "15000", "--", "7.9%", "5").ShouldBeSettings(_console.SettingsOf("loan", "15000", "7.9%", "5"));
        _console.Refusal("loan", "15000", "7.9%", "--", "5", "--yearly").ShouldContain("'--yearly'");
    }

    [Fact]
    public void A_lone_dash_is_a_value() =>
        Should.NotThrow(() => _console.SettingsOf("loan", "15000", "7.9%", "5", "-o", "-"));

    [Fact]
    public void A_flag_given_twice_is_refused() =>
        _console.Refusal("savings", "10000", "5%", "30", "--contribution", "200", "--contribution", "300")
            .ShouldContain("--contribution is given twice");

    [Fact]
    public void A_value_given_by_position_and_by_its_flag_is_refused() =>
        _console.Refusal("loan", "15000", "7.9%", "5", "--amount", "20000").ShouldContain("--amount");

    [Fact]
    public void A_missing_value_is_named()
    {
        _console.Refusal("loan", "15000", "7.9%").ShouldContain("<term>");
        _console.Refusal("pension", "5000", "5%", "25").ShouldContain("<payout years>");
        _console.Refusal("mortgage", "350000").ShouldContain("<rate>");
    }

    [Fact]
    public void A_value_too_many_is_named() => _console.Refusal("loan", "15000", "7.9%", "5", "6").ShouldContain("'6'");

    [Fact]
    public void Flags_that_can_repeat_take_every_value()
    {
        var mortgage = _console.SettingsOf<MortgageSettings>(
            "mortgage", "350000", "4%", "--part", "principal=50000,rate=3.5%", "--part", "principal=20000,rate=2%");
        mortgage.AdditionalParts.Select(part => part.Principal).ShouldBe([50_000m, 20_000m]);

        var pension = _console.SettingsOf<PensionSettings>(
            "pension", "5000", "5%", "25", "20", "--tax", "nl", "--salary", "60000", "--other-income", "1000", "--other-income", "2000");
        pension.OtherIncomes.Select(income => income.Amount).ShouldBe([1_000m, 2_000m]);
    }

    [Fact]
    public void A_flag_without_its_value_is_refused() =>
        _console.Refusal("loan", "15000", "7.9%", "5", "--period").ShouldContain("--period needs a value");

    [Fact]
    public void A_switch_takes_no_value() => _console.Refusal("loan", "15000", "7.9%", "5", "--yearly=true").ShouldContain("--yearly");

    // A list, such as --bands: every word after its flag up to the next flag, a '--' or the end.

    private static RunCommand Run(params string[] args) => Parser.Parse(args).ShouldBeOfType<RunCommand>();

    /// <summary>The engine's values of a command, as typed, in the engine's order.</summary>
    private static string[] EngineValues(RunCommand command) =>
        [.. command.Engine.Values.Select(slot => command.Values.TryGetValue(slot, out var value) ? value.Text : "")];

    [Fact]
    public void A_list_takes_every_word_up_to_the_next_flag()
    {
        var command = Run("savings", "10000", "2%..8%", "30", "--bands", "50%", "95%", "--runs", "1000");

        command.ValuesOf("--bands").ShouldBe(["50%", "95%"]);
        command.ValueOf("--runs").ShouldBe("1000");
        EngineValues(command).ShouldBe(["10000", "2%..8%", "30"]);
    }

    [Fact]
    public void A_list_ends_at_a_double_dash_or_at_the_end_of_the_command()
    {
        var dashed = Run("savings", "--runs", "1000", "--bands", "50%", "95%", "--", "10000", "2%..8%", "30");
        var last = Run("savings", "10000", "2%..8%", "30", "--runs", "1000", "--bands", "50%", "95%");

        dashed.ValuesOf("--bands").ShouldBe(["50%", "95%"]);
        EngineValues(dashed).ShouldBe(["10000", "2%..8%", "30"]);
        last.ValuesOf("--bands").ShouldBe(["50%", "95%"]);
        EngineValues(last).ShouldBe(["10000", "2%..8%", "30"]);
    }

    [Fact]
    public void A_word_starting_with_a_dash_and_a_digit_is_in_a_list_as_it_is_a_value() =>
        Run("savings", "10000", "2%..8%", "30", "--runs", "1000", "--bands", "50%", "-5%").ValuesOf("--bands").ShouldBe(["50%", "-5%"]);

    [Fact]
    public void An_equals_sign_gives_a_list_its_first_word() =>
        Run("savings", "10000", "2%..8%", "30", "--runs", "1000", "--bands=50%", "95%").ValuesOf("--bands").ShouldBe(["50%", "95%"]);

    [Fact]
    public void A_list_without_a_word_is_refused()
    {
        const string message =
            "--bands needs a value: shares with a %, split by spaces, above 0% and below 100% in steps of 0.1%, in any order: " +
            "50% 95% or 99.9%; or fan.";
        _console.Refusal("savings", "10000", "2%..8%", "30", "--runs", "1000", "--bands").ShouldBe(message);
        _console.Refusal("savings", "10000", "2%..8%", "30", "--bands", "--runs", "1000").ShouldBe(message);
    }

    [Fact]
    public void A_list_given_twice_is_refused() =>
        _console.Refusal("savings", "10000", "2%..8%", "30", "--runs", "1000", "--bands", "50%", "--bands", "95%")
            .ShouldBe("--bands is given twice: give it once.");

    [Fact]
    public void When_values_are_missing_after_a_list_the_message_says_where_the_list_ends()
    {
        _console.Refusal("savings", "--runs", "1000", "--bands", "50%", "95%", "10000", "2%..8%", "30").ShouldBe(
            "compound-interest needs <starting amount>, <return> and <years>: interestengine compound-interest <starting amount> " +
            "<return> <years>. Or start from the website's example with --example. --bands takes every word up to the next flag: " +
            "give the values before it, or end it with --.");
        _console.Refusal("savings", "10000", "2%..8%").ShouldNotContain("every word");
    }

    [Fact]
    public async Task An_unknown_engine_gets_a_suggestion()
    {
        var result = await _console.RunAsync("mortage", "350000", "4%");

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("Unknown engine 'mortage'. Did you mean 'mortgage'?");
        result.Out.ShouldBeEmpty();
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public void An_unknown_flag_gets_a_suggestion() =>
        _console.Refusal("loan", "15000", "7.9%", "5", "--paymnt", "300").ShouldContain("Unknown flag '--paymnt'. Did you mean '--payment'?");

    [Fact]
    public void A_flag_of_another_engine_says_so() =>
        _console.Refusal("loan", "15000", "7.9%", "5", "--contribution", "100").ShouldContain("--contribution isn't a flag of loan");

    [Fact]
    public async Task A_mistake_goes_to_standard_error_with_exit_code_2()
    {
        var result = await _console.RunAsync("loan", "15000", "7.9", "5");

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("'7.9' isn't a rate: write it with a %, like 7.9%.");
        result.Out.ShouldBeEmpty();
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task The_short_flags_do_what_their_long_ones_do()
    {
        var quiet = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "results", "-q");
        quiet.ExitCode.ShouldBe(ExitCodes.Done);
        quiet.Out.ShouldBeEmpty();
        quiet.Error.ShouldBeEmpty();
        _console.Files().ShouldBe([$"results/{TestConsole.Prefix}loan.csv"]);

        var verbose = await _console.RunAsync("loan", "15000", "7.9%", "5", "--no-tables", "-v");
        verbose.Error.ShouldContain("14:32:07");

        (await _console.RunAsync("loan", "-h")).Out.ShouldBe((await _console.RunAsync("help", "loan")).Out);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public async Task Help_after_an_engine_shows_its_help_whatever_else_the_command_says(string flag)
    {
        var help = await _console.RunAsync("help", "loan");

        foreach (var args in new[] { new[] { "loan", flag }, ["loan", "15000", "7.9%", "5", flag], ["loan", "15000", flag, "--no-such-flag"] })
        {
            var result = await _console.RunAsync(args);
            result.ExitCode.ShouldBe(ExitCodes.Done);
            result.Out.ShouldBe(help.Out);
        }

        help.Out.ShouldContain("interestengine loan <amount> <rate> <term>");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task Without_a_command_it_shows_the_overview()
    {
        var result = await _console.RunAsync();

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldBe((await _console.RunAsync("help")).Out);
    }

    [Fact]
    public async Task The_version_is_shown_with_the_programs_name()
    {
        var result = await _console.RunAsync("--version");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldStartWith("interestengine ");
        result.OutLines.Count.ShouldBe(1);
    }

    [Fact]
    public async Task The_version_is_the_release_and_its_commit()
    {
        var result = await _console.RunAsync("--version");

        // 1.0.0+3f2a9c1 for a release; the commit is left out when the code was built outside its repository.
        result.Out.ShouldMatch(@"^interestengine \d+\.\d+\.\d+(-[0-9A-Za-z.]+)?(\+[0-9a-f]{7})?\n$");
    }

    [Fact]
    public async Task A_build_of_your_own_says_it_isnt_a_release()
    {
        var result = await _console.RunAsync("--version");

        result.Out.ShouldStartWith("interestengine 0.0.0-dev");
    }
}
