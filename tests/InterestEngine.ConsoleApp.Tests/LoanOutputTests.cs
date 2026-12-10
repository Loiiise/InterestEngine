using InterestEngine.Loan;

namespace InterestEngine.ConsoleApp.Tests;

// The loan's files: the table on standard output and in a file, every cell the report's value rounded once, yearly rows,
// the columns in today's money, the scenarios' files, the percentiles, and the debt below zero.
public class LoanOutputTests : IDisposable
{
    private const string Header =
        "period;year;month;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;" +
        "payment;repayment;total_payments;total_repayments;interest_rate";

    private static readonly string[] Plain = ["loan", "15000", "7.9%", "5"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    private static Dictionary<string, Func<LoanPeriodResult, Amount>> Amounts()
    {
        var amounts = Cells.Common<LoanPeriodResult>();
        amounts["payment"] = result => result.Payment;
        amounts["repayment"] = result => result.Repayment;
        amounts["total_payments"] = result => result.TotalPayments;
        amounts["total_repayments"] = result => result.TotalRepayments;
        return amounts;
    }

    private async Task<LoanReport> ReportOf(params string[] args) =>
        await LoanRunner.RunAsync(
            _console.SettingsOf<LoanSettings>(args), options: new RunnerOptions { CheckLimits = false }, cancellationToken: TestContext.Current.CancellationToken);

    [Fact]
    public async Task The_table_on_standard_output_is_the_expected_path()
    {
        var result = await _console.RunAsync([.. Plain, "-o", "-"]);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        var lines = Text.Lines(result.Out);
        lines.Count.ShouldBe(61);
        lines[0].ShouldBe(Header);
        lines[1].ShouldBe("1;2026;1;EUR;15000.00;-301.48;95.35;14793.87;-301.48;95.35;301.48;206.13;301.48;206.13;0.00635634");
        lines[2].ShouldBe("2;2026;2;EUR;14793.87;-301.48;94.03;14586.42;-602.96;189.38;301.48;207.44;602.96;413.58;0.00635634");
        lines[60].ShouldBe("60;2030;12;EUR;299.58;-301.48;1.90;0.00;-18088.78;3088.78;301.48;299.58;18088.78;15000.00;0.00635634");
        _console.Files().ShouldBeEmpty();
    }

    [Fact]
    public async Task The_file_holds_the_same_table()
    {
        var table = (await _console.RunAsync([.. Plain, "-o", "-"])).Out;

        (await _console.RunAsync(Plain)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{TestConsole.Prefix}loan.csv"]);
        _console.Read($"{TestConsole.Prefix}loan.csv").ShouldBe(table);
    }

    [Fact]
    public async Task Each_cell_is_the_reports_value_rounded_once()
    {
        var report = await ReportOf(Plain);

        var table = CsvTable.Parse((await _console.RunAsync([.. Plain, "-o", "-"])).Out);

        table.ShouldHoldMonths(60);
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts());
        table.ShouldHoldRates(report.Scenarios.Average);
    }

    [Fact]
    public async Task Yearly_rows_add_up_the_months()
    {
        var report = await ReportOf(Plain);
        var years = ScenarioReport<LoanPeriodResult>.Yearly(report.Scenarios.Average, Period.Month);

        var table = CsvTable.Parse((await _console.RunAsync([.. Plain, "--yearly", "-o", "-"])).Out);

        table.Header.ShouldBe(Header.Replace(";month", "").Split(';'));
        table.ShouldHoldYears(5);
        table.ShouldHoldAmounts(years, Amounts());
        table.ShouldHoldRates(years);
    }

    [Fact]
    public async Task A_loan_of_18_months_has_a_last_yearly_row_of_six_months()
    {
        string[] args = ["loan", "15000", "7.9%", "18m"];
        var report = await ReportOf(args);
        var years = ScenarioReport<LoanPeriodResult>.Yearly(report.Scenarios.Average, Period.Month);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "--yearly", "-o", "-"])).Out);

        years[1].PeriodCount.ShouldBe(6);
        table.ShouldHoldYears(2);
        table.ShouldHoldAmounts(years, Amounts());
    }

    [Fact]
    public async Task Inflation_adds_the_columns_in_todays_money()
    {
        string[] args = [.. Plain, "--inflation", "2%"];
        var report = await ReportOf(args);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.Header.ShouldBe((Header + ";inflation_rate;real_interest_rate;price_index;opening_balance_real;adjustment_real;interest_real;" +
            "closing_balance_real;total_adjustments_real;total_interest_real;payment_real;repayment_real;total_payments_real;total_repayments_real").Split(';'));
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(), real: true);
        table.ShouldHoldRates(report.Scenarios.Average, inflation: true);
    }

    [Fact]
    public async Task A_range_writes_the_minimum_and_the_maximum_scenario_too()
    {
        string[] args = ["loan", "15000", "5%..9%", "5"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{TestConsole.Prefix}loan-maximum.csv", $"{TestConsole.Prefix}loan-minimum.csv", $"{TestConsole.Prefix}loan.csv"]);
        _console.Table($"{TestConsole.Prefix}loan.csv").ShouldHoldAmounts(report.Scenarios.Average, Amounts());
        _console.Table($"{TestConsole.Prefix}loan-minimum.csv").ShouldHoldAmounts(report.Scenarios.Minimum!, Amounts());
        _console.Table($"{TestConsole.Prefix}loan-maximum.csv").ShouldHoldAmounts(report.Scenarios.Maximum!, Amounts());
    }

    [Fact]
    public async Task Random_futures_write_the_percentiles()
    {
        string[] args = ["loan", "15000", "5%..9%", "5", "--runs", "100"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldContain($"{TestConsole.Prefix}loan-percentiles.csv");
        _console.Files().Count.ShouldBe(4);
        _console.Table($"{TestConsole.Prefix}loan-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: true, real: false,
            ("closing_balance", LoanReport.Debt), ("total_interest", LoanReport.InterestPaid), ("total_payments", LoanReport.Paid));
    }

    [Fact]
    public async Task Negative_debt_turns_the_balance_columns_over()
    {
        var lines = Text.Lines((await _console.RunAsync([.. Plain, "--negative-debt", "-o", "-"])).Out);

        lines[0].ShouldBe(Header);
        lines[1].ShouldBe("1;2026;1;EUR;-15000.00;301.48;-95.35;-14793.87;301.48;-95.35;301.48;206.13;301.48;206.13;0.00635634");
        lines[60].ShouldBe("60;2030;12;EUR;-299.58;301.48;-1.90;0.00;18088.78;-3088.78;301.48;299.58;18088.78;15000.00;0.00635634");
    }

    [Fact]
    public async Task Negative_debt_turns_the_percentiles_over_too()
    {
        string[] args = ["loan", "15000", "5%..9%", "5", "--runs", "100"];
        var report = await ReportOf(args);

        (await _console.RunAsync([.. args, "--negative-debt"])).ExitCode.ShouldBe(ExitCodes.Done);

        var table = _console.Table($"{TestConsole.Prefix}loan-percentiles.csv");
        for (var row = 0; row < report.Scenarios.RecordedPeriods.Count; row++)
        {
            Cells.ShouldHold(table, row, "closing_balance", TurnedOver(report.Scenarios.Bands(LoanReport.Debt)[row].Nominal));
            Cells.ShouldHold(table, row, "total_interest", TurnedOver(report.Scenarios.Bands(LoanReport.InterestPaid)[row].Nominal));
            Cells.ShouldHold(table, row, "total_payments", report.Scenarios.Bands(LoanReport.Paid)[row].Nominal);
        }
    }

    private static Percentiles TurnedOver(Percentiles percentiles) =>
        new(-percentiles.P90, -percentiles.P75, -percentiles.Median, -percentiles.P25, -percentiles.P10);
}
