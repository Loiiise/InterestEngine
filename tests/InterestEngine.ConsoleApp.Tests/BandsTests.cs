using System.Globalization;
using InterestEngine.CompoundInterest;
using InterestEngine.Data;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Plan;

namespace InterestEngine.ConsoleApp.Tests;

// --bands: the bands of the random futures that the files and the summary have. Read as a list split by spaces and
// refused, with enough futures for each; written with a decimal in every percentile's name, turned over for debts; the narrowest and the widest in the
// summary; the same run as leaving the flag out when it names the standard bands; and never saved as a setting.
public class BandsTests : IDisposable
{
    private static readonly string[] Savings = ["savings", "10000", "2%..8%", "30", "--contribution", "200"];
    private static readonly string[] ShortSavings = ["savings", "10000", "2%..8%", "2", "--contribution", "200"];
    private static readonly string File = $"{TestConsole.Prefix}compound-interest";

    /// <summary>One standard deviation either side of a normal distribution's mean: 100 futures put ten beyond each edge.</summary>
    private static readonly Band OneSigma = Band.Of(68m);

    private static readonly (string, Figure<CompoundInterestPeriodResult>)[] SavingsFigures =
    [
        ("closing_balance", CompoundInterestReport.Balance),
        ("total_interest", CompoundInterestReport.Interest),
        ("total_adjustments", CompoundInterestReport.Contributions),
    ];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static RunnerOptions With(params Band[] bands) => new() { Bands = bands, CheckLimits = false };

    private static string Month(int month) =>
        new DateTime(Expected.ThisYear, 1, 1).AddMonths(month - 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    private static int Rounded(decimal month) => (int)Math.Round(month, MidpointRounding.AwayFromZero);

    private Task<CompoundInterestReport> SavingsReport(string[] args, params Band[] bands) =>
        CompoundInterestRunner.RunAsync(_console.SettingsOf<CompoundInterestSettings>(args), options: With(bands), cancellationToken: Ct);

    // Reading the flag, and the futures each band needs.

    public static TheoryData<string[], string> Refused => new()
    {
        {
            ["--runs", "1000", "--bands", "99%"],
            "--bands 99% needs at least 2,000 random futures, so that ten lie beyond each edge (P0.5 and P99.5): write --runs 2000 or more, or a narrower band, like 98%, which 1,000 allow."
        },
        {
            ["--runs", "1500", "--bands", "50%", "99%"],
            "--bands 99% needs at least 2,000 random futures, so that ten lie beyond each edge (P0.5 and P99.5): write --runs 2000 or more, or a narrower band, like 98.6%, which 1,500 allow."
        },
        {
            ["--runs", "10000", "--bands", "99.9%"],
            "--bands 99.9% needs at least 20,000 random futures, so that ten lie beyond each edge (P0.05 and P99.95): write --runs 20000 or more, or a narrower band, like 99.8%, which 10,000 allow."
        },
        {
            ["--runs", "50"],
            "--runs 50 is too few: the bands need at least 100 random futures, so that ten lie beyond each edge of the wide range (P10 to P90). Write --runs 100 or more, or 0 for none."
        },
        {
            ["--runs", "99", "--bands", "50%"],
            "--runs 99 is too few: the bands need at least 100 random futures, so that ten lie beyond each edge of the wide range (P10 to P90). Write --runs 100 or more, or 0 for none."
        },
        { ["--runs", "1000", "--bands", "95"], "'95' for --bands isn't a share: write it with %, like 95%." },
        { ["--runs", "1000", "--bands", "0.95"], "'0.95' for --bands isn't a share: write it with %, like 95%." },
        { ["--runs", "1000", "--bands", "50%", "95"], "'95' for --bands isn't a share: write it with %, like 95%." },
        {
            ["--runs", "1000", "--bands", "100%"],
            "--bands 100% isn't a band: write a share above 0% and below 100%, like 95%. All the futures would be just the lowest and the highest; the scenarios give the worst and best case."
        },
        { ["--runs", "1000", "--bands", "150%"], "--bands 150% isn't a band: write a share above 0% and below 100%, like 95%." },
        { ["--runs", "1000", "--bands", "0%"], "--bands 0% isn't a band: write a share above 0% and below 100%, like 95%. The median is always written." },
        { ["--runs", "1000", "--bands", "-5%"], "--bands -5% isn't a band: write a share above 0% and below 100%, like 95%." },
        { ["--runs", "1000", "--bands", "95.25%"], "--bands 95.25% has too many decimals: a band goes in steps of 0.1%, like 95% or 99.9%." },
        { ["--runs", "1000", "--bands", "50%", "95%", "50%"], "--bands names 50% twice: name each band once." },
        { ["--runs", "1000", "--bands", "50%", "50.0%"], "--bands names 50% twice: name each band once." },
        { ["--bands", "95%"], "--bands only counts with random futures: add --runs, like --runs 1000, or leave --bands out." },
        { ["--bands", "99%"], "--bands only counts with random futures: add --runs, like --runs 2000, or leave --bands out." },
        { ["--runs", "0", "--bands", "95%"], "--bands only counts with random futures: add --runs, like --runs 1000, or leave --bands out." },
        {
            ["--runs", "1000", "--bands", "fan"],
            "--bands fan needs at least 2,000 random futures, for its widest band, 99% (P0.5 to P99.5): write --runs 2000 or more."
        },
        {
            ["--runs", "2000", "--bands", "fan", "99.9%"],
            "--bands takes fan or shares, not both: write --bands fan, or the shares, like 50% 80% 90% 95% 98% 99% 99.9%."
        },
        { ["--runs", "2000", "--bands", "fna"], "'fna' for --bands isn't a band: did you mean fan? Or write shares with %, like 50% 95%." },
        { ["--runs", "2000", "--bands", "wide"], "'wide' for --bands isn't a band: write fan, or shares with %, like 50% 95%." },
        { ["--runs", "1000", "--bands", "50%,95%"], "'50%,95%' for --bands isn't a band: write fan, or shares with %, like 50% 95%." },
        { ["--runs", "1000", "--bands", "50%,", "95%"], "'50%,' for --bands isn't a band: write fan, or shares with %, like 50% 95%." },
        { ["--runs", "1000", "--bands="], "--bands needs the bands: write shares with %, like 50% 95%, or fan." },
    };

    public static TheoryData<string[]> Accepted => new()
    {
        { ["--runs", "100"] },
        { ["--runs", "100", "--bands", "68%"] },
        { ["--runs", "1000", "--bands", "98%"] },
        { ["--runs", "2000", "--bands", "99%"] },
        { ["--runs", "1500", "--bands", "98.6%"] },
        { ["--runs", "20000", "--bands", "99.9%"] },
        { ["--runs", "400", "--bands", "95%", "50%"] },
        { ["--runs", "1000", "--bands", "50%", "80%", "90%", "95%"] },
        { ["--runs", "2000", "--bands", "fan"] },
        { ["--runs", "2000", "--bands", "FAN"] },
        { ["--runs", "1000", "--bands", "0.1%"] },
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void Bands_that_cant_be_used_are_refused_with_how_to_write_them(string[] flags, string message) =>
        _console.Refusal([.. Savings, .. flags]).ShouldBe(message);

    [Theory]
    [MemberData(nameof(Accepted))]
    public void Bands_with_enough_futures_are_fine(string[] flags) => Should.NotThrow(() => _console.SettingsOf([.. Savings, .. flags]));

    [Fact]
    public async Task A_refused_band_writes_nothing_and_exits_with_code_2()
    {
        var result = await _console.RunAsync([.. Savings, "--runs", "1000", "--bands", "99%"]);

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("--bands 99% needs at least 2,000 random futures");
        result.Out.ShouldBeEmpty();
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task Too_few_futures_for_the_standard_bands_write_nothing_and_exit_with_code_2()
    {
        var result = await _console.RunAsync([.. Savings, "--runs", "50"]);

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("--runs 50 is too few");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task A_settings_file_with_too_few_futures_names_the_setting_in_the_file()
    {
        var file = SettingsFile.Examples().Only([SettingsPart.SettingsPage, SettingsPart.CompoundInterest]);
        file.General!.Scenarios = new ScenarioSettings { IncludeRandomRuns = true, Runs = 50 };
        file.CompoundInterest!.Return = Expected.Range(0.02m, 0.08m);
        _console.Write("savings.json", file.ToJson());

        var result = await _console.RunAsync("savings", "--settings", "savings.json");

        result.ExitCode.ShouldBe(ExitCodes.Settings);
        result.Error.ShouldContain("savings.json");
        result.Error.ShouldContain(
            "must be at least 100, so that ten futures lie beyond each edge of every band: write --runs 100 or more, or 0 for none.");
        _console.Files().ShouldBe(["savings.json"]);
    }

    [Fact]
    public void The_issue_of_too_few_futures_says_how_many_the_bands_need() =>
        IssueTexts.Of(new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 2_000m)).ShouldBe(
            "The number of random futures (--runs) must be at least 2,000, so that ten futures lie beyond each edge of every band: " +
            "write --runs 2000 or more, or 0 for none.");

    // The percentiles file.

    [Fact]
    public async Task Without_bands_every_percentile_has_a_decimal_in_its_name()
    {
        (await _console.RunAsync([.. ShortSavings, "--runs", "100"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{File}-percentiles.csv").Header.ShouldBe(
        [
            "period", "year", "month", "currency",
            "closing_balance_p10_0", "closing_balance_p25_0", "closing_balance_median", "closing_balance_p75_0", "closing_balance_p90_0",
            "total_interest_p10_0", "total_interest_p25_0", "total_interest_median", "total_interest_p75_0", "total_interest_p90_0",
            "total_adjustments_p10_0", "total_adjustments_p25_0", "total_adjustments_median", "total_adjustments_p75_0", "total_adjustments_p90_0",
        ]);
    }

    [Theory]
    [InlineData("50% 80%")]
    [InlineData("80% 50%")]
    [InlineData("50.0% 80%")]
    public async Task The_standard_bands_written_out_are_the_same_run_as_leaving_them_out(string bands)
    {
        string[] args = [.. ShortSavings, "--inflation", "1%..3%", "--runs", "100", "--no-prefix"];
        var plain = await _console.RunAsync(args);
        var percentiles = _console.Read("compound-interest-percentiles.csv");

        var written = await _console.RunAsync([.. args, "--bands", .. bands.Split(' ')]);

        written.ExitCode.ShouldBe(ExitCodes.Done);
        written.Out.ShouldBe(plain.Out);
        _console.Read("compound-interest-percentiles.csv").ShouldBe(percentiles);
    }

    [Fact]
    public async Task The_bands_asked_for_replace_the_standard_ones_from_the_lowest_percentile_to_the_highest()
    {
        string[] args = [.. ShortSavings, "--bands", "50%", "95%", "--runs", "400"];
        var report = await SavingsReport(args, Band.Of(95m));

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        var table = _console.Table($"{File}-percentiles.csv");
        table.Header.Take(9).ShouldBe(
        [
            "period", "year", "month", "currency",
            "closing_balance_p2_5", "closing_balance_p25_0", "closing_balance_median", "closing_balance_p75_0", "closing_balance_p97_5",
        ]);
        table.ShouldHoldPercentiles(report.Scenarios, monthly: true, real: false, [Band.Likely, Band.Of(95m)], SavingsFigures);
    }

    [Fact]
    public async Task One_band_gives_the_median_and_its_two_edges()
    {
        string[] args = [.. ShortSavings, "--runs", "400", "--bands", "95%"];
        var report = await SavingsReport(args, Band.Of(95m));

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        var table = _console.Table($"{File}-percentiles.csv");
        table.Header.ShouldBe(
        [
            "period", "year", "month", "currency",
            "closing_balance_p2_5", "closing_balance_median", "closing_balance_p97_5",
            "total_interest_p2_5", "total_interest_median", "total_interest_p97_5",
            "total_adjustments_p2_5", "total_adjustments_median", "total_adjustments_p97_5",
        ]);
        table.ShouldHoldPercentiles(report.Scenarios, monthly: true, real: false, [Band.Of(95m)], SavingsFigures);
    }

    [Fact]
    public async Task A_fan_writes_six_bands_with_two_thousand_futures()
    {
        string[] args = [.. ShortSavings, "--runs", "2000", "--bands", "fan"];
        var report = await SavingsReport(args, [.. Band.Fan]);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        var table = _console.Table($"{File}-percentiles.csv");
        table.Header.Take(17).ShouldBe(
        [
            "period", "year", "month", "currency",
            "closing_balance_p0_5", "closing_balance_p1_0", "closing_balance_p2_5", "closing_balance_p5_0", "closing_balance_p10_0",
            "closing_balance_p25_0", "closing_balance_median", "closing_balance_p75_0", "closing_balance_p90_0", "closing_balance_p95_0",
            "closing_balance_p97_5", "closing_balance_p99_0", "closing_balance_p99_5",
        ]);
        table.ShouldHoldPercentiles(report.Scenarios, monthly: true, real: false, Band.Fan, SavingsFigures);
    }

    [Fact]
    public async Task A_percentile_with_two_decimals_is_named_with_both()
    {
        string[] args = ["savings", "10000", "2%..8%", "1", "--runs", "20000", "--bands", "99.9%"];
        var report = await SavingsReport(args, Band.Of(99.9m));

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        var table = _console.Table($"{File}-percentiles.csv");
        table.Header.Take(7).ShouldBe(
            ["period", "year", "month", "currency", "closing_balance_p0_05", "closing_balance_median", "closing_balance_p99_95"]);
        table.ShouldHoldPercentiles(report.Scenarios, monthly: true, real: false, [Band.Of(99.9m)], SavingsFigures);
    }

    [Fact]
    public async Task The_bands_have_todays_money_with_inflation()
    {
        string[] args = [.. ShortSavings, "--inflation", "1%..3%", "--runs", "100", "--bands", "68%"];
        var report = await SavingsReport(args, OneSigma);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        var table = _console.Table($"{File}-percentiles.csv");
        table.Header.ShouldContain("closing_balance_real_p16_0");
        table.Header.ShouldContain("closing_balance_real_p84_0");
        table.ShouldHoldPercentiles(report.Scenarios, monthly: true, real: true, [OneSigma], SavingsFigures);
    }

    [Fact]
    public async Task A_loans_percentiles_have_the_bands_asked_for()
    {
        string[] args = ["loan", "15000", "5%..9%", "5", "--runs", "100", "--bands", "68%"];
        var report = await LoanRunner.RunAsync(_console.SettingsOf<LoanSettings>(args), options: With(OneSigma), cancellationToken: Ct);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{TestConsole.Prefix}loan-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: true, real: false, [OneSigma],
            ("closing_balance", LoanReport.Debt), ("total_interest", LoanReport.InterestPaid), ("total_payments", LoanReport.Paid));
    }

    [Fact]
    public async Task A_debt_below_zero_turns_every_band_over()
    {
        string[] args = ["loan", "15000", "5%..9%", "5", "--runs", "100", "--bands", "68%"];
        var report = await LoanRunner.RunAsync(_console.SettingsOf<LoanSettings>(args), options: With(OneSigma), cancellationToken: Ct);

        (await _console.RunAsync([.. args, "--negative-debt"])).ExitCode.ShouldBe(ExitCodes.Done);

        var table = _console.Table($"{TestConsole.Prefix}loan-percentiles.csv");
        for (var row = 0; row < report.Scenarios.RecordedPeriods.Count; row++)
        {
            var debt = report.Scenarios.Bands(LoanReport.Debt)[row].Nominal;
            Cells.ShouldHold(table, row, "closing_balance", debt.Negated(), [OneSigma]);
            Cells.ShouldHold(table, row, "total_interest", report.Scenarios.Bands(LoanReport.InterestPaid)[row].Nominal.Negated(), [OneSigma]);
            Cells.ShouldHold(table, row, "total_payments", report.Scenarios.Bands(LoanReport.Paid)[row].Nominal, [OneSigma]);

            // The lowest percentile is the largest debt.
            table[row, "closing_balance_p16_0"].ShouldBe(Expected.Cents(-debt[OneSigma].High));
        }
    }

    [Fact]
    public async Task A_mortgages_percentiles_have_the_bands_asked_for()
    {
        string[] args = ["mortgage", "350000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--runs", "100", "--bands", "68%"];
        var report = await MortgageRunner.RunAsync(_console.SettingsOf<MortgageSettings>(args), options: With(OneSigma), cancellationToken: Ct);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{TestConsole.Prefix}mortgage-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: true, real: false, [OneSigma],
            ("payment", MortgageReport.Payment), ("closing_balance", MortgageReport.Debt), ("total_interest", MortgageReport.InterestPaid));
    }

    [Fact]
    public async Task A_pensions_percentiles_have_the_bands_asked_for()
    {
        string[] args = ["pension", "5000", "2%..8%", "25", "20", "--tax", "nl", "--salary", "60000", "--runs", "100", "--bands", "68%"];
        var report = await PensionRunner.RunAsync(_console.SettingsOf<PensionSettings>(args), options: With(OneSigma), cancellationToken: Ct);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{TestConsole.Prefix}pension-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: false, real: false, [OneSigma],
            ("closing_balance", PensionReport.Pot), ("alternative_closing_balance", PensionReport.Alternative),
            ("advantage", PensionReport.Advantage), ("total_net_payouts", PensionReport.NetPayouts));
    }

    [Fact]
    public async Task A_plans_percentiles_and_milestones_have_the_bands_asked_for()
    {
        string[] args = ["plan", "--example", "--runs", "100", "--bands", "68%"];
        var report = await PlanRunner.RunAsync(_console.SettingsOf<PlanSettings>(args), options: With(OneSigma), cancellationToken: Ct);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{TestConsole.Prefix}plan-percentiles.csv")
            .ShouldHoldPercentiles(report.Scenarios, monthly: true, real: true, [OneSigma], ("closing_balance", PlanReport.NetWorth));
        var milestones = _console.Table($"{TestConsole.Prefix}plan-milestones.csv");
        milestones.Header.ShouldBe(
        [
            "milestone", "name", "period", "year", "month", "minimum_period", "maximum_period",
            "share", "period_p16_0", "period_median", "period_p84_0",
        ]);
        for (var row = 0; row < report.Milestones.Count; row++)
        {
            var months = report.Milestones[row].Month.ShouldNotBeNull();
            milestones[row, "period_p16_0"].ShouldBe(Rounded(months[OneSigma].Low).ToString(CultureInfo.InvariantCulture));
            milestones[row, "period_median"].ShouldBe(Rounded(months.Median).ToString(CultureInfo.InvariantCulture));
            milestones[row, "period_p84_0"].ShouldBe(Rounded(months[OneSigma].High).ToString(CultureInfo.InvariantCulture));
        }
    }

    // A file wider than a spreadsheet.

    /// <summary>Every band there is: 0.1% to 99.9%, in steps of 0.1%.</summary>
    private static string[] EveryBand =>
        [.. Enumerable.Range(1, 999).Select(tenths => (tenths / 10m).ToString("0.#", CultureInfo.InvariantCulture) + "%")];

    /// <summary>A taxed mortgage with a home value and inflation: twelve figures in the percentiles file, six of them real.</summary>
    private static readonly string[] WideMortgage =
    [
        "mortgage", "350000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--inflation", "1%..3%",
        "--tax", "nl", "--income", "65000", "--home-value", "400000", "--runs", "20000",
    ];

    [Fact]
    public async Task A_percentiles_file_wider_than_a_spreadsheet_is_announced()
    {
        _console.Cancellation = new CancellationToken(canceled: true);

        var result = await _console.RunAsync([.. WideMortgage, "--bands", .. EveryBand]);

        result.ExitCode.ShouldBe(ExitCodes.Stopped);
        result.Error.ShouldContain(
            "The percentiles file has 23,992 columns, more than a spreadsheet opens (16,384). It's written in full; Excel and " +
            "LibreOffice show the first 16,384.");
    }

    [Fact]
    public async Task A_percentiles_file_a_spreadsheet_opens_isnt_announced()
    {
        _console.Cancellation = new CancellationToken(canceled: true);

        var result = await _console.RunAsync([.. WideMortgage, "--bands", "fan"]);

        result.Error.ShouldNotContain("more than a spreadsheet opens");
    }

    [Fact]
    public async Task Without_a_percentiles_file_its_width_isnt_announced()
    {
        _console.Cancellation = new CancellationToken(canceled: true);

        var result = await _console.RunAsync([.. WideMortgage, "--bands", .. EveryBand, "--no-tables"]);

        result.Error.ShouldNotContain("more than a spreadsheet opens");
    }

    // The summary.

    [Fact]
    public async Task The_summary_names_each_band_by_the_website_words_or_its_share()
    {
        var result = await _console.RunAsync([.. Savings, "--runs", "1000", "--bands", "50%", "95%"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines.ShouldContain("                   most likely   likely range               middle 95%");
        result.OutLines.ShouldContain("  Final balance     207,526.84   189,602.09 to 226,336.47   164,544.62 to 262,151.65");
        result.OutLines.ShouldContain("  Interest earned   125,526.84   107,602.09 to 144,336.47    82,544.62 to 180,151.65");
        result.OutLines.ShouldContain("  Contributions      72,000.00");
        result.Out.ShouldNotContain("wide range");
    }

    [Fact]
    public async Task One_band_is_one_range_in_the_summary()
    {
        var result = await _console.RunAsync([.. Savings, "--runs", "1000", "--bands", "95%"]);

        result.OutLines.ShouldContain("                   most likely   middle 95%");
        result.OutLines.ShouldContain("  Final balance     207,526.84   164,544.62 to 262,151.65");
        result.Out.ShouldNotContain("likely range");
    }

    [Fact]
    public async Task The_wide_range_keeps_its_name_without_the_likely_one()
    {
        var result = await _console.RunAsync([.. Savings, "--runs", "1000", "--bands", "80%", "95%"]);

        var header = result.OutLines.First(line => line.Contains("most likely", StringComparison.Ordinal));
        header.ShouldContain("wide range (8 in 10)");
        header.ShouldContain("middle 95%");
        header.ShouldNotContain("likely range");
        result.Line("Final balance").ShouldContain("176,321.16 to 242,262.80");
        result.Line("Final balance").ShouldContain("164,544.62 to 262,151.65");
    }

    [Fact]
    public async Task Three_bands_show_the_narrowest_and_the_widest_and_point_to_the_file()
    {
        var result = await _console.RunAsync([.. Savings, "--runs", "1000", "--bands", "50%", "80%", "95%"]);

        result.OutLines.ShouldContain("                   most likely   likely range               middle 95%");
        result.OutLines.ShouldContain("  Final balance     207,526.84   189,602.09 to 226,336.47   164,544.62 to 262,151.65");
        result.OutLines.ShouldContain("The percentiles file has all three bands.");
        result.Out.ShouldNotContain("176,321.16");
    }

    [Fact]
    public async Task A_fan_shows_the_middle_half_and_the_middle_99_percent()
    {
        var result = await _console.RunAsync([.. ShortSavings, "--runs", "2000", "--bands", "fan"]);

        var header = result.OutLines.First(line => line.Contains("most likely", StringComparison.Ordinal));
        header.ShouldContain("likely range");
        header.ShouldContain("middle 99%");
        result.OutLines.ShouldContain("The percentiles file has all six bands.");
    }

    [Fact]
    public async Task Without_a_percentiles_file_the_summary_says_which_bands_it_shows()
    {
        var result = await _console.RunAsync([.. Savings, "--runs", "1000", "--bands", "50%", "80%", "95%", "--no-tables"]);

        result.OutLines.ShouldContain("The summary shows the narrowest and the widest of the three bands.");
        result.Out.ShouldNotContain("The percentiles file");
    }

    [Fact]
    public async Task A_milestone_in_the_summary_has_the_months_of_the_band_asked_for()
    {
        string[] args = ["plan", "--example", "--runs", "100", "--bands", "68%", "--no-tables"];
        var report = await PlanRunner.RunAsync(_console.SettingsOf<PlanSettings>(args), options: With(OneSigma), cancellationToken: Ct);

        var result = await _console.RunAsync(args);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines.First(line => line.Contains("most likely", StringComparison.Ordinal)).ShouldContain("middle 68%");
        foreach (var outcome in report.Milestones)
        {
            var months = outcome.Month.ShouldNotBeNull();
            var line = result.Line(outcome.Name);
            line.ShouldContain(Month(Rounded(months.Median)));
            var (low, high) = (Rounded(months[OneSigma].Low), Rounded(months[OneSigma].High));
            if (low != high)
            {
                line.ShouldContain($"{Month(low)} to {Month(high)}");
            }
        }
    }

    // Not a setting.

    [Fact]
    public async Task The_settings_file_of_a_run_doesnt_keep_its_bands()
    {
        string[] args = [.. ShortSavings, "--runs", "100", "--no-prefix", "--no-tables", "--save-settings"];
        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);
        var plain = _console.Read("compound-interest-settings.json");

        (await _console.RunAsync([.. args, "--bands", "68%"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Read("compound-interest-settings.json").ShouldBe(plain);
    }

    // Help.

    [Fact]
    public async Task The_help_of_bands_explains_them_with_the_futures_each_needs()
    {
        var result = await _console.RunAsync("help", "--bands");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldStartWith("--bands <share>...|fan");
        result.Out.ShouldContain("50% 80% 90% 95% 98% 99%");
        result.Out.ShouldContain("--bands 50% 95%");
        result.Out.ShouldContain("isn't a confidence interval");
        result.Out.ShouldContain("closing_balance_p2_5");
        result.OutLines.ShouldContain(line => line.StartsWith("Default", StringComparison.Ordinal) && line.EndsWith("50% 80%", StringComparison.Ordinal));
        result.OutLines.ShouldContain(line => line.StartsWith("Needs", StringComparison.Ordinal) && line.Contains("--runs", StringComparison.Ordinal));
        foreach (var (band, edges, futures) in new[]
                 {
                     ("50%", "P25 to P75", "100"), ("80%", "P10 to P90", "100"), ("95%", "P2.5 to P97.5", "400"),
                     ("99%", "P0.5 to P99.5", "2,000"), ("99.9%", "P0.05 to P99.95", "20,000"),
                 })
        {
            var row = result.OutLines.Single(line => line.TrimStart().StartsWith(band + " ", StringComparison.Ordinal));
            row.ShouldContain(edges);
            row.TrimEnd().ShouldEndWith(futures);
        }
    }

    [Fact]
    public async Task The_help_of_runs_points_to_the_bands_and_their_hundred_futures()
    {
        var result = await _console.RunAsync("help", "--runs");

        result.Out.ShouldContain("--bands");
        result.Out.ShouldContain("at least 100");
    }

    [Fact]
    public async Task The_help_on_the_files_names_the_percentiles_with_their_decimal()
    {
        var result = await _console.RunAsync("help", "output");

        result.Out.ShouldContain("closing_balance_p10_0");
        result.Out.ShouldContain("--bands");
    }
}
