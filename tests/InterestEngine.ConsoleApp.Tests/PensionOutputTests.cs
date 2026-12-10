using InterestEngine.Pension;

namespace InterestEngine.ConsoleApp.Tests;

// The pension's files: a row per year, the tax columns and the alternative with a prefix when taxed, and the percentiles.
public class PensionOutputTests : IDisposable
{
    private const string Header =
        "period;year;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;" +
        "contribution;payout;total_contributions;total_payouts;interest_rate";

    private const string File = TestConsole.Prefix + "pension";

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    private static Dictionary<string, Func<PensionPeriodResult, Amount>> Amounts(bool taxed = false)
    {
        var amounts = Cells.Common<PensionPeriodResult>();
        amounts["contribution"] = result => result.Contribution;
        amounts["payout"] = result => result.Payout;
        amounts["total_contributions"] = result => result.TotalContributions;
        amounts["total_payouts"] = result => result.TotalPayouts;
        if (taxed)
        {
            amounts["deducted_contribution"] = result => result.DeductedContribution;
            amounts["tax_refund"] = result => result.TaxRefund;
            amounts["net_contribution"] = result => result.NetContribution;
            amounts["payout_tax"] = result => result.PayoutTax;
            amounts["net_payout"] = result => result.NetPayout;
            amounts["total_tax_refunds"] = result => result.TotalTaxRefunds;
            amounts["total_payout_tax"] = result => result.TotalPayoutTax;
            amounts["total_net_payouts"] = result => result.TotalNetPayouts;
            amounts["advantage"] = result => result.Advantage;
            amounts["alternative_opening_balance"] = result => result.Alternative.OpeningBalance;
            amounts["alternative_adjustment"] = result => result.Alternative.Adjustment;
            amounts["alternative_interest"] = result => result.Alternative.Interest;
            amounts["alternative_closing_balance"] = result => result.Alternative.ClosingBalance;
            amounts["alternative_total_adjustments"] = result => result.Alternative.TotalAdjustments;
            amounts["alternative_total_interest"] = result => result.Alternative.TotalInterest;
            amounts["alternative_contribution"] = result => result.Alternative.Contribution;
            amounts["alternative_payout"] = result => result.Alternative.Payout;
            amounts["alternative_total_contributions"] = result => result.Alternative.TotalContributions;
            amounts["alternative_total_payouts"] = result => result.Alternative.TotalPayouts;
            amounts["alternative_tax"] = result => result.Alternative.Tax;
            amounts["alternative_total_tax"] = result => result.Alternative.TotalTax;
            amounts["alternative_net_payout"] = result => result.Alternative.NetPayout;
            amounts["alternative_total_net_payouts"] = result => result.Alternative.TotalNetPayouts;
            amounts["alternative_deferred_tax"] = result => result.Alternative.DeferredTax;
        }

        return amounts;
    }

    private async Task<PensionReport> ReportOf(params string[] args) =>
        await PensionRunner.RunAsync(
            _console.SettingsOf<PensionSettings>(args), options: new RunnerOptions { CheckLimits = false },
            cancellationToken: TestContext.Current.CancellationToken);

    [Fact]
    public async Task An_untaxed_pension_has_a_row_per_year_without_the_alternative()
    {
        string[] args = ["pension", "5000", "5%", "25", "20"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{File}.csv"]);
        var table = _console.Table($"{File}.csv");
        table.Header.ShouldBe(Header.Split(';'));
        table.ShouldHoldYears(45);
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts());
        table.ShouldHoldRates(report.Scenarios.Average);
    }

    [Fact]
    public async Task A_taxed_pension_adds_the_tax_columns_and_the_alternative()
    {
        string[] args = ["pension", "5000", "5%", "25", "20", "--tax", "nl", "--salary", "60000", "--state-pension", "19500"];
        var report = await ReportOf(args);

        var table = CsvTable.Parse((await _console.RunAsync([.. args, "-o", "-"])).Out);

        table.Header.ShouldBe(Header.Replace(";interest_rate",
            ";deducted_contribution;tax_refund;net_contribution;payout_tax;net_payout;total_tax_refunds;total_payout_tax;total_net_payouts;" +
            "advantage;alternative_opening_balance;alternative_adjustment;alternative_interest;alternative_closing_balance;" +
            "alternative_total_adjustments;alternative_total_interest;alternative_contribution;alternative_payout;" +
            "alternative_total_contributions;alternative_total_payouts;alternative_tax;alternative_total_tax;alternative_net_payout;" +
            "alternative_total_net_payouts;alternative_deferred_tax;interest_rate").Split(';'));
        table.ShouldHoldYears(45);
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(taxed: true));
    }

    [Fact]
    public async Task The_example_has_its_ranges_and_todays_money()
    {
        var report = await ReportOf("pension", "--example");

        (await _console.RunAsync("pension", "--example")).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Files().ShouldBe([$"{File}-maximum.csv", $"{File}-minimum.csv", $"{File}.csv"]);
        var table = _console.Table($"{File}.csv");
        table.ShouldHoldAmounts(report.Scenarios.Average, Amounts(taxed: true), real: true);
        table.ShouldHoldRates(report.Scenarios.Average, inflation: true);
    }

    [Fact]
    public async Task The_percentiles_of_a_taxed_pension_compare_both_routes()
    {
        string[] args = ["pension", "5000", "2%..8%", "25", "20", "--tax", "nl", "--salary", "60000", "--runs", "100"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{File}-percentiles.csv").ShouldHoldPercentiles(
            report.Scenarios, monthly: false, real: false,
            ("closing_balance", PensionReport.Pot), ("alternative_closing_balance", PensionReport.Alternative),
            ("advantage", PensionReport.Advantage), ("total_net_payouts", PensionReport.NetPayouts));
    }

    [Fact]
    public async Task The_percentiles_of_an_untaxed_pension_have_the_pot()
    {
        string[] args = ["pension", "5000", "2%..8%", "25", "20", "--runs", "100"];
        var report = await ReportOf(args);

        (await _console.RunAsync(args)).ExitCode.ShouldBe(ExitCodes.Done);

        _console.Table($"{File}-percentiles.csv").ShouldHoldPercentiles(report.Scenarios, monthly: false, real: false, ("closing_balance", PensionReport.Pot));
    }
}
