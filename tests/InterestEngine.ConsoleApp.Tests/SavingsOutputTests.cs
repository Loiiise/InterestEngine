using InterestEngine.CompoundInterest;

namespace InterestEngine.ConsoleApp.Tests;

// Compound interest's files: the design's samples, the columns that come with inflation, taxes and withdrawals, the
// scenarios' files and the percentiles of the futures.
public class SavingsOutputTests : IDisposable
{
    private const string Header =
        "period;year;month;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;contribution;interest_rate";

    private const string File = TestConsole.Prefix + "compound-interest";

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    private static Dictionary<string, Func<CompoundInterestPeriodResult, Amount>> Amounts()
    {
        var amounts = Cells.Common<CompoundInterestPeriodResult>();
        amounts["contribution"] = result => result.Contribution;
        return amounts;
    }

    private async Task<CompoundInterestReport> ReportOf(params string[] args) =>
        await CompoundInterestRunner.RunAsync(
            _console.SettingsOf<CompoundInterestSettings>(args), options: new RunnerOptions { CheckLimits = false },
            cancellationToken: TestContext.Current.CancellationToken);

    [Fact]
    public async Task Yearly_rows_are_the_designs_sample()
    {
        var lines = Text.Lines((await _console.RunAsync("savings", "10000", "5%", "30", "--contribution", "200", "--yearly", "-o", "-")).Out);

        lines.Count.ShouldBe(31);
        lines[0].ShouldBe("period;year;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;contribution;interest_rate");
        lines[1].ShouldBe("1;2026;EUR;10000.00;2400.00;564.52;12964.52;2400.00;564.52;2400.00;0.05000000");
        lines[2].ShouldBe("2;2027;EUR;12964.52;2400.00;712.74;16077.26;4800.00;1277.26;2400.00;0.05000000");
        lines[30].ShouldBe("30;2055;EUR;194756.65;2400.00;9802.35;206958.99;72000.00;124958.99;2400.00;0.05000000");
    }

    [Fact]
    public async Task Monthly_rows_have_the_monthly_rate()
    {
        string[] args = ["savings", "10000", "5%", "30", "--contribution", "200"];
        var report = await ReportOf(args);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.Header.ShouldBe(Header.Split(';'));
        table.ShouldHoldMonths(360);
        table[0, "interest"].ShouldBe("41.56");
        table[0, "interest_rate"].ShouldBe("0.00407412");
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts());
        table.ShouldHoldRates(report.Scenarios.Average);
    }

    [Fact]
    public async Task Inflation_adds_the_columns_in_todays_money()
    {
        string[] args = ["savings", "10000", "5%", "30", "--inflation", "2%"];
        var report = await ReportOf(args);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.Header.ShouldBe((Header + ";inflation_rate;real_interest_rate;price_index;opening_balance_real;adjustment_real;interest_real;" +
            "closing_balance_real;total_adjustments_real;total_interest_real;contribution_real").Split(';'));
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(), real: true);
        table.ShouldHoldRates(report.Scenarios.Average, inflation: true);
    }

    [Fact]
    public async Task Taxes_add_the_tax_columns()
    {
        string[] args = ["savings", "100000", "5%", "10", "--tax", "nl"];
        var report = await ReportOf(args);
        var amounts = Amounts();
        amounts["tax"] = result => result.Tax;
        amounts["total_tax"] = result => result.TotalTax;
        amounts["deferred_tax"] = result => result.DeferredTax;

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.Header.ShouldBe(Header.Replace(";contribution;", ";contribution;tax;total_tax;deferred_tax;").Split(';'));
        table.ShouldHoldAmounts(report.Scenarios.Average, amounts);
    }

    [Fact]
    public async Task A_withdrawal_adds_the_shortfall_and_the_planned_contribution()
    {
        string[] args = ["savings", "100000", "3%", "30", "--contribution", "-500"];
        var report = await ReportOf(args);
        var amounts = Amounts();
        amounts["shortfall"] = result => result.Shortfall;
        amounts["planned_contribution"] = result => result.PlannedContribution;

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.Header.ShouldBe(Header.Replace(";contribution;", ";contribution;shortfall;planned_contribution;").Split(';'));
        table.ShouldHoldAmounts(report.Scenarios.Average, amounts);
    }

    [Fact]
    public async Task Yearly_rows_add_up_the_months()
    {
        string[] args = ["savings", "10000", "5%", "30", "--contribution", "200", "--inflation", "2%"];
        var report = await ReportOf(args);
        var years = ScenarioReport<CompoundInterestPeriodResult>.Yearly(report.Scenarios.Average, Period.Month);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "--yearly", "-o", "-"])).Out);

        table.ShouldHoldYears(30);
        table.ShouldHoldAmounts(years, Amounts(), real: true);
        table.ShouldHoldRates(years, inflation: true);
    }

    [Fact]
    public async Task A_yearly_pot_has_yearly_rows_of_its_own()
    {
        string[] args = ["savings", "10000", "5%", "30", "--contribution", "2400", "--period", "year"];
        var report = await ReportOf(args);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.ShouldHoldYears(30);
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts());
    }

    [Fact]
    public async Task Random_futures_write_four_files_with_the_percentiles_at_the_year_ends()
    {
        string[] args = ["savings", "10000", "2%..8%", "30", "--contribution", "200", "--runs", "1000"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{File}-maximum.csv", $"{File}-minimum.csv", $"{File}-percentiles.csv", $"{File}.csv"]);
        var percentiles = _console.Table($"{File}-percentiles.csv");
        percentiles.ShouldHoldPercentiles(
            report.Scenarios, monthly: true, real: false,
            ("closing_balance", CompoundInterestReport.Balance), ("total_interest", CompoundInterestReport.Interest),
            ("total_adjustments", CompoundInterestReport.Contributions));
        percentiles.Rows.Count.ShouldBe(30);
        percentiles[29, "period"].ShouldBe("360");
        percentiles[29, "closing_balance_median"].ShouldBe("207526.84");
        percentiles[29, "closing_balance_p25_0"].ShouldBe("189602.09");
        percentiles[29, "closing_balance_p75_0"].ShouldBe("226336.47");
        percentiles[29, "closing_balance_p10_0"].ShouldBe("176321.16");
        percentiles[29, "closing_balance_p90_0"].ShouldBe("242262.80");
        _console.Table($"{File}.csv").ShouldHoldAmounts(report.Scenarios.Average, Amounts());
    }

    [Fact]
    public async Task The_percentiles_have_todays_money_with_inflation()
    {
        string[] args = ["savings", "10000", "2%..8%", "30", "--inflation", "1%..3%", "--runs", "100"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{File}-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: true, real: true,
            ("closing_balance", CompoundInterestReport.Balance), ("total_interest", CompoundInterestReport.Interest),
            ("total_adjustments", CompoundInterestReport.Contributions));
    }

    [Fact]
    public async Task The_percentiles_do_not_change_with_yearly_rows()
    {
        string[] args = ["savings", "10000", "2%..8%", "5", "--runs", "100"];

        (await _console.RunAsync([.. args, "--no-prefix"])).ExitCode.ShouldBe(ExitCodes.Done);
        var monthly = _console.Read("compound-interest-percentiles.csv");
        (await _console.RunAsync([.. args, "--no-prefix", "--yearly"])).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Read("compound-interest-percentiles.csv").ShouldBe(monthly);
        Text.Lines(monthly).Count.ShouldBe(61);
    }
}
