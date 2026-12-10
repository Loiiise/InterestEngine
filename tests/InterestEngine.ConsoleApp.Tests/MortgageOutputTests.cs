using InterestEngine.Loan;
using InterestEngine.Mortgage;

namespace InterestEngine.ConsoleApp.Tests;

// The mortgage's files: its columns with and without a home value and taxes, the example's three files, the loan parts
// in a long file, the debt below zero, and the percentiles of what it writes.
public class MortgageOutputTests : IDisposable
{
    private const string Header =
        "period;year;month;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;" +
        "payment;repayment;total_payments;total_repayments;deductible_interest;interest_rate";

    private const string File = TestConsole.Prefix + "mortgage";

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    private static Dictionary<string, Func<MortgagePeriodResult, Amount>> Amounts(bool home = false, bool taxed = false)
    {
        var amounts = Cells.Common<MortgagePeriodResult>();
        amounts["payment"] = result => result.Payment;
        amounts["repayment"] = result => result.Repayment;
        amounts["total_payments"] = result => result.TotalPayments;
        amounts["total_repayments"] = result => result.TotalRepayments;
        amounts["deductible_interest"] = result => result.DeductibleInterest;
        if (home)
        {
            amounts["home_value"] = result => result.HomeValue;
            amounts["equity"] = result => result.Equity;
        }

        if (taxed)
        {
            amounts["imputed_rent"] = result => result.ImputedRent;
            amounts["excess_imputed_rent_deduction"] = result => result.ExcessImputedRentDeduction;
            amounts["tax_benefit"] = result => result.TaxBenefit;
            amounts["net_payment"] = result => result.NetPayment;
            amounts["total_tax_benefit"] = result => result.TotalTaxBenefit;
            amounts["total_net_payments"] = result => result.TotalNetPayments;
        }

        return amounts;
    }

    private async Task<MortgageReport> ReportOf(params string[] args) =>
        await MortgageRunner.RunAsync(
            _console.SettingsOf<MortgageSettings>(args), options: new RunnerOptions { CheckLimits = false },
            cancellationToken: TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_plain_mortgage_writes_one_file_with_its_own_columns()
    {
        string[] args = ["mortgage", "350000", "4%"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{File}.csv"]);
        var table = _console.Table($"{File}.csv");
        table.Header.ShouldBe(Header.Split(';'));
        table.ShouldHoldMonths(360);
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts());
        table.ShouldHoldRates(report.Scenarios.Average);
    }

    [Fact]
    public async Task A_home_value_adds_the_home_value_and_equity()
    {
        string[] args = ["mortgage", "350000", "4%", "--home-value", "400000"];
        var report = await ReportOf(args);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.Header.ShouldBe(Header.Replace(";deductible_interest;", ";deductible_interest;home_value;equity;").Split(';'));
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(home: true));
    }

    [Fact]
    public async Task The_example_writes_three_files_with_every_column()
    {
        var report = await ReportOf("mortgage", "--example");

        var result = await _console.RunAsync("mortgage", "--example");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        _console.Files().ShouldBe([$"{File}-maximum.csv", $"{File}-minimum.csv", $"{File}.csv"]);
        var table = _console.Table($"{File}.csv");
        table.Header.ShouldBe(("period;year;month;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;" +
            "payment;repayment;total_payments;total_repayments;deductible_interest;home_value;equity;imputed_rent;excess_imputed_rent_deduction;" +
            "tax_benefit;net_payment;total_tax_benefit;total_net_payments;interest_rate;inflation_rate;real_interest_rate;price_index;" +
            "opening_balance_real;adjustment_real;interest_real;closing_balance_real;total_adjustments_real;total_interest_real;payment_real;" +
            "repayment_real;total_payments_real;total_repayments_real;deductible_interest_real;home_value_real;equity_real;imputed_rent_real;" +
            "excess_imputed_rent_deduction_real;tax_benefit_real;net_payment_real;total_tax_benefit_real;total_net_payments_real").Split(';'));
        table.ShouldHoldMonths(360);
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(home: true, taxed: true), real: true);
        table.ShouldHoldRates(report.Scenarios.Average, inflation: true);
        _console.Table($"{File}-minimum.csv").ShouldHoldAmounts(report.Scenarios.Minimum!, Amounts(home: true, taxed: true), real: true);
        _console.Table($"{File}-maximum.csv").ShouldHoldAmounts(report.Scenarios.Maximum!, Amounts(home: true, taxed: true), real: true);
    }

    [Fact]
    public async Task Loan_parts_go_to_a_long_file_with_a_row_per_part_per_month()
    {
        string[] args = ["mortgage", "250000", "4%", "--part", "principal=100000,rate=3.5%,repayment=interest-only"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{File}-parts.csv", $"{File}.csv"]);
        var parts = _console.Table($"{File}-parts.csv");
        parts.Header.ShouldBe(("period;year;month;part;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;" +
            "total_interest;payment;repayment;total_payments;total_repayments;interest_rate").Split(';'));
        parts.Rows.Count.ShouldBe(720);
        var rows = report.Scenarios.Average.SelectMany(result => result.Parts).ToList();
        var amounts = Cells.Common<LoanPeriodResult>();
        amounts["payment"] = result => result.Payment;
        amounts["repayment"] = result => result.Repayment;
        amounts["total_payments"] = result => result.TotalPayments;
        amounts["total_repayments"] = result => result.TotalRepayments;
        parts.ShouldHoldAmounts(rows, amounts);
        parts.ShouldHoldRates(rows);
        parts.Column("part").Take(4).ShouldBe(["1", "2", "1", "2"]);
        parts.Column("period").Take(4).ShouldBe(["1", "1", "2", "2"]);
        parts[0, "opening_balance"].ShouldBe("150000.00");
        parts[1, "opening_balance"].ShouldBe("100000.00");
        parts[719, "year"].ShouldBe("2055");
        parts[719, "month"].ShouldBe("12");
    }

    [Fact]
    public async Task With_a_range_the_parts_have_their_scenarios_too()
    {
        (await _console.RunAsync("mortgage", "250000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%",
            "--part", "principal=100000,rate=3.5%")).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe(
        [
            $"{File}-maximum.csv", $"{File}-minimum.csv", $"{File}-parts-maximum.csv", $"{File}-parts-minimum.csv", $"{File}-parts.csv", $"{File}.csv",
        ]);
    }

    [Fact]
    public async Task Negative_debt_turns_the_balances_over_but_not_the_payments()
    {
        var table = CsvTable.Parse((await _console.RunAsync("mortgage", "350000", "4%", "--home-value", "400000", "--negative-debt", "-o", "-")).Out);
        var plain = CsvTable.Parse((await _console.RunAsync("mortgage", "350000", "4%", "--home-value", "400000", "-o", "-")).Out);

        table[0, "opening_balance"].ShouldBe("-350000.00");
        foreach (var label in Cells.CommonLabels)
        {
            table[5, label].ShouldBe(Expected.Cents(-decimal.Parse(plain[5, label], System.Globalization.CultureInfo.InvariantCulture)));
        }

        foreach (var label in new[] { "payment", "repayment", "total_payments", "total_repayments", "deductible_interest", "home_value", "equity" })
        {
            table[5, label].ShouldBe(plain[5, label]);
        }
    }

    [Fact]
    public async Task The_percentiles_have_each_figure_whose_column_is_written()
    {
        string[] args = ["mortgage", "350000", "4%", "--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--runs", "100"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{File}-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: true, real: false,
            ("payment", MortgageReport.Payment), ("closing_balance", MortgageReport.Debt), ("total_interest", MortgageReport.InterestPaid));
    }

    [Fact]
    public async Task A_taxed_mortgage_with_a_home_has_every_figure_in_its_percentiles()
    {
        string[] args = ["mortgage", "--example", "--runs", "100"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{File}-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: true, real: true,
            ("payment", MortgageReport.Payment), ("closing_balance", MortgageReport.Debt), ("home_value", MortgageReport.HomeValue),
            ("equity", MortgageReport.Equity), ("total_interest", MortgageReport.InterestPaid), ("total_tax_benefit", MortgageReport.TaxBenefits));
    }
}
