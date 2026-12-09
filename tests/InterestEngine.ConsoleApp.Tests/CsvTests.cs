using System.Globalization;

namespace InterestEngine.ConsoleApp.Tests;

// How the CSV writes: numbers rounded once, half away from zero, with the decimal mark and no thousands separator; --exact;
// fields quoted as RFC 4180 says; separators and decimal marks; UTF-8 without a byte order mark and lines ending in \n.
public class CsvTests : IDisposable
{
    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    [Theory]
    [InlineData("1234.5", 2, '.', "1234.50")]
    [InlineData("1234.5", 2, ',', "1234,50")]
    [InlineData("1234567.891", 2, '.', "1234567.89")]
    [InlineData("0.005", 2, '.', "0.01")]
    [InlineData("-0.005", 2, '.', "-0.01")]
    [InlineData("2.675", 2, '.', "2.68")]
    [InlineData("-0.004", 2, '.', "0.00")]
    [InlineData("0", 2, '.', "0.00")]
    [InlineData("-15000", 2, '.', "-15000.00")]
    [InlineData("0.006356341234", 8, '.', "0.00635634")]
    [InlineData("0.05", 8, '.', "0.05000000")]
    [InlineData("1.104080805", 8, ',', "1,10408081")]
    public void A_number_is_rounded_once_half_away_from_zero(string value, int decimals, char mark, string expected) =>
        CsvFormat.Number(decimal.Parse(value, CultureInfo.InvariantCulture), decimals, mark).ShouldBe(expected);

    [Theory]
    [InlineData("1.23456789012345", '.', "1.23456789012345")]
    [InlineData("1.23456789012345", ',', "1,23456789012345")]
    [InlineData("15000", '.', "15000")]
    [InlineData("-301.4812", '.', "-301.4812")]
    public void Exact_writes_every_digit_the_engine_has(string value, char mark, string expected) =>
        CsvFormat.Number(decimal.Parse(value, CultureInfo.InvariantCulture), 2, mark, exact: true).ShouldBe(expected);

    [Theory]
    [InlineData("Spaardoel", ';', "Spaardoel")]
    [InlineData("Huis gekocht", ';', "Huis gekocht")]
    [InlineData("a;b", ';', "\"a;b\"")]
    [InlineData("a,b", ';', "a,b")]
    [InlineData("a,b", ',', "\"a,b\"")]
    [InlineData("a\tb", '\t', "\"a\tb\"")]
    [InlineData("say \"hi\"", ';', "\"say \"\"hi\"\"\"")]
    [InlineData("two\nlines", ';', "\"two\nlines\"")]
    [InlineData("two\rlines", ';', "\"two\rlines\"")]
    [InlineData("", ';', "")]
    public void A_field_is_quoted_when_it_holds_the_separator_a_quote_or_a_line_end(string text, char separator, string expected) =>
        CsvFormat.Field(text, separator).ShouldBe(expected);

    [Fact]
    public async Task A_file_is_utf8_without_a_byte_order_mark_with_lines_ending_in_a_line_feed()
    {
        (await _console.RunAsync("loan", "15000", "7.9%", "5")).ExitCode.ShouldBe(ExitCodes.Done);

        var bytes = _console.Bytes($"{TestConsole.Prefix}loan.csv");
        bytes[0].ShouldBe((byte)'p');
        bytes.ShouldNotContain((byte)'\r');
        bytes[^1].ShouldBe((byte)'\n');
    }

    [Fact]
    public async Task The_table_on_standard_output_ends_its_lines_with_a_line_feed_too()
    {
        _console.NewLine = "\r\n";

        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "-");

        result.Out.ShouldNotContain('\r');
        Text.Lines(result.Out).Count.ShouldBe(61);
    }

    [Fact]
    public async Task The_separator_and_the_decimal_mark_can_be_set()
    {
        var comma = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "-", "--separator", ",");
        Text.Lines(comma.Out)[1].ShouldStartWith("1,2026,1,EUR,15000.00,-301.48,95.35,");

        var tab = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "-", "--separator", "tab");
        Text.Lines(tab.Out)[1].ShouldStartWith("1\t2026\t1\tEUR\t15000.00\t");

        var dutch = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "-", "--decimal", ",");
        Text.Lines(dutch.Out)[1].ShouldBe("1;2026;1;EUR;15000,00;-301,48;95,35;14793,87;-301,48;95,35;301,48;206,13;301,48;206,13;0,00635634");
    }

    [Theory]
    [InlineData("--separator", ",", "--decimal", ",")]
    [InlineData("--separator", "ab", null, null)]
    [InlineData("--separator", "\"", null, null)]
    [InlineData("--separator", "", null, null)]
    [InlineData("--separator", "\n", null, null)]
    [InlineData("--decimal", ";", null, null)]
    [InlineData("--decimal", "x", null, null)]
    public void A_separator_or_decimal_mark_that_would_break_the_file_is_refused(string flag, string value, string? other, string? otherValue)
    {
        string[] args = ["loan", "15000", "7.9%", "5", flag, value, .. other is null ? [] : new[] { other, otherValue! }];

        _console.Refusal(args).ShouldContain(flag);
    }

    [Fact]
    public async Task Exact_writes_the_engines_digits_in_the_file()
    {
        var settings = _console.SettingsOf<LoanSettings>("loan", "15000", "7.9%", "5");
        var report = await LoanRunner.RunAsync(settings, cancellationToken: TestContext.Current.CancellationToken);

        var result = await _console.RunAsync("loan", "15000", "7.9%", "5", "-o", "-", "--exact");
        var table = CsvTable.Parse(result.Out);

        table[0, "interest"].ShouldBe(report.Scenarios.Average[0].Interest.Nominal.ToString(CultureInfo.InvariantCulture));
        table[0, "interest_rate"].ShouldBe(report.Scenarios.Average[0].InterestRate.ToString(CultureInfo.InvariantCulture));
    }
}
