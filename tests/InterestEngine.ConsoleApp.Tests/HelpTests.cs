namespace InterestEngine.ConsoleApp.Tests;

// Help: the overview with every engine, from-settings and the disclaimer; each engine's help with its values and every
// flag it takes; from-settings' help; every flag's own help, with or without its dashes and for one engine; help on the
// output and on settings files; suggestions for typos.
public class HelpTests : IDisposable
{
    private static readonly string[] EveryEngine =
        [
            "--inflation", "--start-year", "--runs", "--bands", "--seed", "--movement", "--correlation", "--persistence", "--example", "--settings",
            "--engine-settings", "--tax-settings", "--inflation-settings",
        ];

    private static readonly string[] Output =
        [
            "--output", "--name", "--run-folder", "--no-prefix", "--no-tables", "--save-settings", "--save-summary", "--separator", "--decimal",
            "--yearly", "--exact", "--columns", "--drop-columns", "--save-raw-output", "--verbose", "--quiet",
        ];

    private static readonly Dictionary<string, string[]> Own = new()
    {
        ["compound-interest"] =
            ["--starting-amount", "--return", "--years", "--contribution", "--period", "--contribution-growth", "--contribution-timing", "--rate-convention", "--tax", "--asset-class"],
        ["loan"] = ["--amount", "--rate", "--term", "--repayment", "--payment", "--period", "--rate-convention", "--negative-debt"],
        ["mortgage"] =
        [
            "--amount", "--rate", "--term", "--repayment", "--fixed-period", "--follow-up-rate", "--deduction-period", "--part", "--home-value",
            "--home-value-growth", "--rate-convention", "--tax", "--income", "--other-income", "--state-pension-year", "--negative-debt",
        ],
        ["pension"] =
        [
            "--contribution", "--return", "--saving-years", "--payout-years", "--starting-capital", "--contribution-growth", "--tax", "--salary",
            "--state-pension", "--state-pension-year", "--pension-accrual", "--other-income", "--alternative-asset-class",
        ],
        ["plan"] = ["--years", "--starting-cash", "--tax"],
    };

    private static readonly Dictionary<string, string> Usage = new()
    {
        ["compound-interest"] = "interestengine compound-interest <starting amount> <return> <years>",
        ["loan"] = "interestengine loan <amount> <rate> <term>",
        ["mortgage"] = "interestengine mortgage <amount> <rate>",
        ["pension"] = "interestengine pension <contribution> <return> <saving years> <payout years>",
        ["plan"] = "interestengine plan <settings file or link>",
    };

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<string> Engines => [.. Own.Keys];

    public static TheoryData<string> Flags => [.. EveryEngine.Concat(Output).Concat(Own.Values.SelectMany(flags => flags)).Distinct()];

    [Fact]
    public async Task The_overview_names_every_engine_and_ends_with_the_disclaimer()
    {
        var result = await _console.RunAsync("help");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldContain("Usage:");
        foreach (var usage in Usage.Values)
        {
            result.Out.ShouldContain(usage);
        }

        result.Out.ShouldContain("savings");
        result.Out.ShouldContain("interestengine from-settings <settings file or link>");
        result.Out.ShouldContain("interestengine help <engine>");
        result.Out.ShouldContain("interestengine help output | settings");
        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
        result.Error.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Engines))]
    public async Task An_engines_help_has_its_values_and_every_flag_it_takes(string engine)
    {
        var result = await _console.RunAsync("help", engine);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldContain(Usage[engine]);
        foreach (var flag in Own[engine].Concat(EveryEngine))
        {
            result.Out.ShouldContain(flag);
        }
    }

    [Fact]
    public async Task From_settings_has_its_own_help_with_every_flag_it_takes()
    {
        var result = await _console.RunAsync("help", "from-settings");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldContain("interestengine from-settings <settings file or link>");
        result.Out.ShouldContain("interestengine from-settings --example");
        foreach (var flag in EveryEngine.Concat(Output).Append("--tax"))
        {
            result.Out.ShouldContain(flag);
        }

        result.Out.ShouldContain("every engine");
        result.Out.ShouldContain("--engine-settings Mortgage");
        result.Out.ShouldNotContain("--rate");
        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
    }

    [Theory]
    [InlineData("--engine-settings", "engine")]
    [InlineData("--tax-settings", "tax setting")]
    [InlineData("--inflation-settings", "inflation setting")]
    public async Task The_help_of_a_settings_flag_says_it_takes_names_or_all_from_a_file(string flag, string what)
    {
        var help = (await _console.RunAsync("help", flag)).Out;

        help.ShouldStartWith(flag + " <name>... | all");
        help.ShouldContain(what);
        help.ShouldContain("all");
        help.ShouldContain("--settings");
        help.ShouldContain("Examples:");
    }

    [Fact]
    public async Task The_help_of_engine_settings_says_an_engine_command_runs_the_first_of_its_kind() =>
        (await _console.RunAsync("help", "--engine-settings")).Out.ShouldContain("the first");

    [Fact]
    public async Task Help_on_an_engines_flag_for_from_settings_says_it_isnt_one_of_its_flags()
    {
        var result = await _console.RunAsync("help", "from-settings", "--rate");

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("--rate isn't a flag of from-settings");
    }

    [Fact]
    public async Task Help_on_settings_explains_the_lists_of_a_file()
    {
        var help = (await _console.RunAsync("help", "settings")).Out;

        foreach (var text in new[] { "from-settings", "--engine-settings", "--tax-settings", "--inflation-settings", "version 1" })
        {
            help.ShouldContain(text);
        }
    }

    [Fact]
    public async Task Savings_has_the_help_of_compound_interest() =>
        (await _console.RunAsync("help", "savings")).Out.ShouldBe((await _console.RunAsync("help", "compound-interest")).Out);

    [Fact]
    public async Task An_engines_help_shows_the_defaults() =>
        (await _console.RunAsync("help", "mortgage")).Out.ShouldContain("30y");

    [Theory]
    [MemberData(nameof(Flags))]
    public async Task Every_flag_has_its_own_help_with_or_without_its_dashes(string flag)
    {
        var result = await _console.RunAsync("help", flag);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldStartWith(flag);
        result.Out.Length.ShouldBeGreaterThan(100);
        (await _console.RunAsync("help", flag.TrimStart('-'))).Out.ShouldBe(result.Out);
    }

    [Theory]
    [InlineData("-o", "--output")]
    [InlineData("-v", "--verbose")]
    [InlineData("-q", "--quiet")]
    public async Task A_short_flag_has_the_help_of_its_long_one(string shortFlag, string longFlag) =>
        (await _console.RunAsync("help", shortFlag)).Out.ShouldBe((await _console.RunAsync("help", longFlag)).Out);

    [Fact]
    public async Task The_help_of_runs_says_what_it_does_its_value_default_needs_and_examples()
    {
        var help = (await _console.RunAsync("help", "--runs")).Out;

        help.ShouldStartWith("--runs <number>");
        help.ShouldContain("every engine");
        help.ShouldContain("Default");
        help.ShouldContain("off");
        help.ShouldContain("--seed");
        help.ShouldContain("--movement");
        help.ShouldContain("percentiles");
        help.ShouldContain("Examples:");
    }

    [Theory]
    [InlineData("--starting-amount")]
    [InlineData("--amount")]
    [InlineData("--home-value")]
    public async Task The_help_of_an_amount_says_an_underscore_may_group_its_digits(string flag)
    {
        var help = Text.Words((await _console.RunAsync("help", flag)).Out);

        help.ShouldContain("no thousands separators but _ between digits if you like, like 350000, 350_000 or 1234.56");
    }

    [Fact]
    public async Task The_overview_shows_an_underscore_in_an_example() =>
        (await _console.RunAsync("help")).Out.ShouldContain("  interestengine mortgage 350_000 4% --fixed-period 10y --follow-up-rate 3%..6% --runs 1000\n");

    [Fact]
    public async Task The_help_of_part_explains_its_keys()
    {
        var help = (await _console.RunAsync("help", "--part")).Out;

        foreach (var key in new[] { "principal=", "rate=", "repayment=", "term=", "fixed-period=", "deduction-period=" })
        {
            help.ShouldContain(key);
        }

        help.ShouldContain("mortgage");
        help.ShouldContain("-parts.csv");
    }

    [Fact]
    public async Task The_help_of_name_says_which_characters_a_name_uses()
    {
        var help = (await _console.RunAsync("help", "--name")).Out;

        help.ShouldContain("'-' and '_'");
        help.ShouldContain("195");
    }

    [Fact]
    public async Task A_flag_that_means_something_else_per_engine_explains_each_or_one()
    {
        var all = (await _console.RunAsync("help", "--tax")).Out;
        all.ShouldContain("box 3 on the pot");
        all.ShouldContain("hypotheekrenteaftrek");
        all.ShouldContain("jaarruimte");

        var mortgage = await _console.RunAsync("help", "mortgage", "--tax");
        mortgage.ExitCode.ShouldBe(ExitCodes.Done);
        mortgage.Out.ShouldContain("hypotheekrenteaftrek");
        mortgage.Out.ShouldNotContain("box 3 on the pot");
    }

    [Fact]
    public async Task Help_on_the_output_explains_the_files_and_columns()
    {
        var help = (await _console.RunAsync("help", "output")).Out;

        foreach (var text in new[] { "period", "month", "currency", "price_index", "total_interest", "_real", "-minimum.csv", "-percentiles.csv", "--negative-debt", "-o" })
        {
            help.ShouldContain(text);
        }
    }

    [Fact]
    public async Task Help_on_settings_explains_files_links_standard_input_and_the_tax_countries()
    {
        var result = await _console.RunAsync("help", "settings");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        foreach (var text in new[] { "--settings", "Export page", "#settings=", "standard input", "--save-settings", "--example", "--tax", "nl", "european-union" })
        {
            result.Out.ShouldContain(text);
        }

        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
    }

    [Fact]
    public async Task The_plans_help_names_its_file_by_position_or_by_flag()
    {
        var help = (await _console.RunAsync("help", "plan")).Out;

        help.ShouldContain("<settings file or link>, --settings");
        help.ShouldContain("interestengine plan --example");
    }

    [Fact]
    public async Task The_plans_tax_has_its_own_help()
    {
        var help = await _console.RunAsync("help", "plan", "--tax");

        help.ExitCode.ShouldBe(ExitCodes.Done);
        help.Out.ShouldContain("plan");
        help.Out.ShouldNotContain("box 3 on the pot");
    }

    [Fact]
    public async Task A_typo_in_help_gets_a_suggestion()
    {
        var engine = await _console.RunAsync("help", "mortage");
        engine.ExitCode.ShouldBe(ExitCodes.Usage);
        engine.Error.ShouldContain("Did you mean 'mortgage'?");

        var flag = await _console.RunAsync("help", "--rnus");
        flag.ExitCode.ShouldBe(ExitCodes.Usage);
        flag.Error.ShouldContain("Did you mean '--runs'?");
    }

    [Fact]
    public async Task Help_on_a_flag_an_engine_does_not_take_says_so()
    {
        var result = await _console.RunAsync("help", "loan", "--contribution");

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("--contribution isn't a flag of loan");
    }
}
