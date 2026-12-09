using System.Globalization;

namespace InterestEngine.ConsoleApp.Tests;

// The summary: the settings in words, the report's headline values in the website's words, the range between the scenarios
// or the futures' percentiles, today's money with inflation, the files written, and the disclaimer at the end.
public class SummaryTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    [Fact]
    public async Task Savings_with_fixed_rates()
    {
        var result = await _console.RunAsync("savings", "10000", "5%", "30", "--contribution", "200");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldBe("Compound interest in EUR: 10,000.00 at 5% for 30 years, 200.00 a month. No inflation, no taxes.");
        result.Line("Final balance").ShouldContain("206,958.99");
        result.Line("Interest earned").ShouldContain("124,958.99");
        result.Line("Contributions").ShouldContain("72,000.00");
        result.Out.ShouldContain($"Wrote {TestConsole.Prefix}compound-interest.csv (360 rows).");
        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
        result.Error.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_loan()
    {
        var result = await _console.RunAsync("loan", "15000", "7.9%", "5");

        result.OutLines[0].ShouldBe("Loan in EUR: 15,000.00 at 7.9% over 5 years, annuity, paid monthly. No inflation.");
        result.Line("First payment").ShouldContain("301.48");
        result.Line("Total interest").ShouldContain("3,088.78");
        result.Line("Total paid").ShouldContain("18,088.78");
        result.Line("Paid off").Trim().ShouldBe("Paid off in month 60, December 2030");
        result.Out.ShouldContain($"Wrote {TestConsole.Prefix}loan.csv (60 rows).");
        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
    }

    [Fact]
    public async Task A_fixed_payment_loan_says_in_which_month_it_is_paid_off()
    {
        string[] args = ["loan", "15000", "7.9%", "10", "--payment", "500"];
        var report = await LoanRunner.RunAsync(_console.SettingsOf<LoanSettings>(args), cancellationToken: TestContext.Current.CancellationToken);
        var month = report.PaidOffPeriod.ShouldNotBeNull();
        var when = new DateTime(2026, 1, 1).AddMonths(month - 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        var result = await _console.RunAsync(args);

        result.Line("Paid off").Trim().ShouldBe($"Paid off in month {month}, {when}");
    }

    [Fact]
    public async Task The_mortgage_example_with_the_range_between_its_scenarios()
    {
        var result = await _console.RunAsync("mortgage", "--example");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldBe("Mortgage in EUR: 350,000.00 at 4% for 10 years, then 3% to 6%; annuity over 30 years. Home 400,000.00.");
        result.OutLines[1].ShouldBe("Inflation 0.2% to 4.4%. Taxed: Netherlands 2026, income 65,000.00.");
        result.Line("First payment").ShouldContain("1,670.95");
        result.Line("First year, net a month").ShouldContain("1,213.50");
        result.Line("Payment after the fixed period").ShouldContain("1,744.49");
        result.Line("Payment after the fixed period").ShouldContain("1,529.27 to 1,975.51");
        result.Line("Total interest").ShouldContain("269,192.45");
        result.Line("Total interest").ShouldContain("217,538.94 to 324,637.94");
        result.Line("Total tax benefit").ShouldContain("92,158.02");
        result.Line("Total tax benefit").ShouldContain("58,711.18 to 123,696.45");
        result.Line("Equity at the end").ShouldContain("773,487.62");
        result.Line("Equity at the end").ShouldContain("423,861.45 to 1,394,358.51");
        result.Line("in today's money").ShouldContain("391,006.84");
        result.Line("in today's money").ShouldContain("383,141.76 to 399,201.60");
        result.Out.ShouldContain("Wrote 3 files, 360 rows each:");
        result.Out.ShouldContain($"{TestConsole.Prefix}mortgage.csv");
        result.Out.ShouldContain($"{TestConsole.Prefix}mortgage-minimum.csv");
        result.Out.ShouldContain($"{TestConsole.Prefix}mortgage-maximum.csv");
        Text.Words(result.Out).ShouldEndWith(Text.Disclaimer);
    }

    [Fact]
    public async Task Savings_with_random_futures_give_the_most_likely_value_and_two_ranges()
    {
        var result = await _console.RunAsync("savings", "10000", "2%..8%", "30", "--contribution", "200", "--runs", "1000");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldBe("Compound interest in EUR: 10,000.00 at 2% to 8% for 30 years, 200.00 a month. No inflation, no taxes.");
        result.OutLines[1].ShouldBe("1,000 random futures, seed 42.");
        var header = result.OutLines.First(line => line.Contains("most likely", StringComparison.Ordinal));
        header.ShouldContain("likely range");
        header.ShouldContain("wide range (8 in 10)");
        result.Line("Final balance").ShouldContain("207,526.84");
        result.Line("Final balance").ShouldContain("189,602.09 to 226,336.47");
        result.Line("Final balance").ShouldContain("176,321.16 to 242,262.80");
        result.Line("Interest earned").ShouldContain("125,526.84");
        result.Line("Interest earned").ShouldContain("107,602.09 to 144,336.47");
        result.Line("Interest earned").ShouldContain("94,321.16 to 160,262.80");
        result.Line("Contributions").ShouldContain("72,000.00");
        result.Out.ShouldContain("Wrote 4 files:");
        result.Line($"{TestConsole.Prefix}compound-interest.csv").ShouldContain("the expected path, 360 rows");
        result.Line($"{TestConsole.Prefix}compound-interest-minimum.csv").ShouldContain("the minimum scenario, 360 rows");
        result.Line($"{TestConsole.Prefix}compound-interest-maximum.csv").ShouldContain("the maximum scenario, 360 rows");
        result.Line($"{TestConsole.Prefix}compound-interest-percentiles.csv").ShouldContain("the futures' percentiles, 30 rows");
    }

    [Fact]
    public async Task Inflation_adds_a_line_in_todays_money()
    {
        string[] args = ["savings", "10000", "5%", "30", "--inflation", "2%"];
        var report = await CompoundInterestRunner.RunAsync(
            _console.SettingsOf<CompoundInterestSettings>(args), cancellationToken: TestContext.Current.CancellationToken);

        var result = await _console.RunAsync(args);

        result.Line("Final balance").ShouldContain(Expected.Money(report.FinalBalance.Nominal.Median));
        result.Line("in today's money").ShouldContain(Expected.Money(report.FinalBalance.Real.Median));
    }

    [Fact]
    public async Task A_taxed_pension()
    {
        string[] args = ["pension", "5000", "5%", "25", "20", "--tax", "nl", "--salary", "60000", "--state-pension", "19500"];
        var report = await PensionRunner.RunAsync(_console.SettingsOf<PensionSettings>(args), cancellationToken: TestContext.Current.CancellationToken);
        var advantage = report.FinalAdvantage.Nominal.Median;

        var result = await _console.RunAsync(args);

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.OutLines[0].ShouldStartWith("Pension in EUR: ");
        result.Line("Pot at retirement").ShouldContain(Expected.Money(report.PotAtRetirement.Nominal.Median));
        result.Line("Payout a year").ShouldContain(Expected.Money(report.FirstPayout));
        result.Line("Payout a year, after tax").ShouldContain(Expected.Money(report.FirstNetPayout));
        result.Line(advantage >= 0m ? "Better off than investing yourself" : "Worse off than investing yourself")
            .ShouldContain(Expected.Money(Math.Abs(advantage)));
        result.Line("Tax back while saving").ShouldContain(Expected.Money(report.TotalTaxRefunds));
    }

    [Fact]
    public async Task An_untaxed_pension_leaves_out_what_only_taxes_give()
    {
        var result = await _console.RunAsync("pension", "5000", "5%", "25", "20");

        result.Line("Pot at retirement");
        result.Line("Payout a year");
        result.Out.ShouldNotContain("after tax");
        result.Out.ShouldNotContain("Tax back while saving");
        result.Out.ShouldNotContain("investing yourself");
    }

    [Fact]
    public async Task A_plain_mortgage_leaves_out_what_it_does_not_have()
    {
        var result = await _console.RunAsync("mortgage", "350000", "4%");

        result.Line("First payment");
        result.Line("Total interest");
        result.Out.ShouldNotContain("Total tax benefit");
        result.Out.ShouldNotContain("Equity at the end");
        result.Out.ShouldNotContain("First year, net a month");
        result.Out.ShouldNotContain("Payment after the fixed period");
        result.Out.ShouldNotContain("today's money");
    }

    [Fact]
    public async Task No_tables_says_no_files_were_written()
    {
        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "--no-tables");

        result.Out.ShouldContain("No files written (--no-tables).");
        result.Line("First payment").ShouldContain("301.48");
    }

    [Fact]
    public async Task With_a_dash_the_summary_goes_to_standard_error()
    {
        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "-");

        result.Out.ShouldNotContain("First payment");
        result.Error.ShouldContain("First payment");
        Text.Words(result.Error).ShouldEndWith(Text.Disclaimer);
    }

    [Fact]
    public async Task Quiet_shows_nothing()
    {
        var result = await _console.RunAsync("mortgage", "--example", "-q");

        result.ExitCode.ShouldBe(ExitCodes.Done);
        result.Out.ShouldBeEmpty();
        result.Error.ShouldBeEmpty();
        _console.Files().Count.ShouldBe(3);
    }
}
