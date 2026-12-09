namespace InterestEngine.ConsoleApp.Tests;

// A flag the calculation would ignore is refused, with the reason; the same flag where it counts is fine. Each "counts
// when" of the design, both ways, and the flags that don't go together.
public class RefusalTests : IDisposable
{
    private static readonly string[] Savings = ["savings", "10000", "5%", "30"];
    private static readonly string[] SavingsRange = ["savings", "10000", "2%..8%", "30"];
    private static readonly string[] Loan = ["loan", "15000", "7.9%", "5"];
    private static readonly string[] Mortgage = ["mortgage", "350000", "4%"];
    private static readonly string[] TaxedMortgage = ["mortgage", "350000", "4%", "--tax", "nl", "--income", "65000", "--home-value", "400000"];
    private static readonly string[] Pension = ["pension", "5000", "5%", "25", "20"];
    private static readonly string[] TaxedPension = ["pension", "5000", "5%", "25", "20", "--tax", "nl", "--salary", "60000"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<RefusalCase> Cases =>
    [
        new RefusalCase("the asset class of an untaxed pot", "--asset-class", [.. Savings, "--asset-class", "savings"], [.. Savings, "--tax", "nl", "--asset-class", "savings"]),
        new RefusalCase("the income of an untaxed mortgage", "--income", [.. Mortgage, "--income", "65000"], TaxedMortgage),
        new RefusalCase("another income of an untaxed mortgage", "--other-income", [.. Mortgage, "--other-income", "1000"], [.. TaxedMortgage, "--other-income", "1000"]),
        new RefusalCase("the state pension year of an untaxed mortgage", "--state-pension-year", [.. Mortgage, "--state-pension-year", "2050"], [.. TaxedMortgage, "--state-pension-year", "2050"]),
        new RefusalCase("the salary of an untaxed pension", "--salary", [.. Pension, "--salary", "60000"], TaxedPension),
        new RefusalCase("the state pension of an untaxed pension", "--state-pension", [.. Pension, "--state-pension", "19500"], [.. TaxedPension, "--state-pension", "19500"]),
        new RefusalCase("the state pension year of an untaxed pension", "--state-pension-year", [.. Pension, "--state-pension-year", "2052"], [.. TaxedPension, "--state-pension-year", "2052"]),
        new RefusalCase("the pension accrual of an untaxed pension", "--pension-accrual", [.. Pension, "--pension-accrual", "1500"], [.. TaxedPension, "--pension-accrual", "1500"]),
        new RefusalCase("another income of an untaxed pension", "--other-income", [.. Pension, "--other-income", "1000"], [.. TaxedPension, "--other-income", "1000"]),
        new RefusalCase("the alternative of an untaxed pension", "--alternative-asset-class", [.. Pension, "--alternative-asset-class", "savings"], [.. TaxedPension, "--alternative-asset-class", "savings"]),
        new RefusalCase("a payment of a linear loan", "--payment", [.. Loan, "--repayment", "linear", "--payment", "300"], [.. Loan, "--payment", "300"]),
        new RefusalCase("a follow-up rate without a fixed period", "--follow-up-rate", [.. Mortgage, "--follow-up-rate", "3%"], [.. Mortgage, "--fixed-period", "10y", "--follow-up-rate", "3%"]),
        new RefusalCase("a follow-up rate after a part's fixed period", "--follow-up-rate", [.. Mortgage, "--part", "principal=50000,rate=3%", "--follow-up-rate", "3%"],
            [.. Mortgage, "--part", "principal=50000,rate=3%,fixed-period=10y", "--follow-up-rate", "3%"]),
        new RefusalCase("the growth of no home value", "--home-value-growth", [.. Mortgage, "--home-value-growth", "2%"], [.. Mortgage, "--home-value", "400000", "--home-value-growth", "2%"]),
        new RefusalCase("the growth of no contribution", "--contribution-growth", [.. Savings, "--contribution-growth", "2%"], [.. Savings, "--contribution", "200", "--contribution-growth", "2%"]),
        new RefusalCase("the timing of no contribution", "--contribution-timing", [.. Savings, "--contribution-timing", "end"], [.. Savings, "--contribution", "200", "--contribution-timing", "end"]),
        new RefusalCase("the growth of a pension's zero contribution", "--contribution-growth", ["pension", "0", "5%", "25", "20", "--contribution-growth", "inflation"], [.. Pension, "--contribution-growth", "inflation"]),
        new RefusalCase("random futures without a range", "--runs", [.. Savings, "--runs", "1000"], [.. SavingsRange, "--runs", "1000"]),
        new RefusalCase("random futures with inflation as the range", "--runs", [.. Savings, "--runs", "1000"], [.. Savings, "--inflation", "1%..3%", "--runs", "1000"]),
        new RefusalCase("random futures of a loan without a range", "--runs", [.. Loan, "--runs", "100"], ["loan", "15000", "5%..9%", "5", "--runs", "100"]),
        new RefusalCase("random futures of a mortgage without a range", "--runs", [.. Mortgage, "--runs", "100"], [.. Mortgage, "--fixed-period", "10y", "--follow-up-rate", "3%..6%", "--runs", "100"]),
        new RefusalCase("a seed without futures", "--seed", [.. SavingsRange, "--seed", "7"], [.. SavingsRange, "--runs", "100", "--seed", "7"]),
        new RefusalCase("a movement without futures", "--movement", [.. SavingsRange, "--movement", "independent"], [.. SavingsRange, "--runs", "100", "--movement", "independent"]),
        new RefusalCase("a correlation without futures", "--correlation", [.. SavingsRange, "--correlation", "0.5"], [.. SavingsRange, "--runs", "100", "--correlation", "0.5"]),
        new RefusalCase("a persistence without futures", "--persistence", [.. SavingsRange, "--persistence", "0.5"], [.. SavingsRange, "--runs", "100", "--persistence", "0.5"]),
        new RefusalCase("yearly rows without tables", "--yearly", [.. Loan, "--no-tables", "--yearly"], [.. Loan, "--yearly"]),
        new RefusalCase("a separator without tables", "--separator", [.. Loan, "--no-tables", "--separator", ","], [.. Loan, "--separator", ","]),
        new RefusalCase("a decimal mark without tables", "--decimal", [.. Loan, "--no-tables", "--decimal", ","], [.. Loan, "--decimal", ","]),
        new RefusalCase("every digit without tables", "--exact", [.. Loan, "--no-tables", "--exact"], [.. Loan, "-o", "-", "--exact"]),
        new RefusalCase("a name without files", "--name", [.. Loan, "-o", "-", "--name", "car"], [.. Loan, "--name", "car"]),
        new RefusalCase("a run folder without files", "--run-folder", [.. Loan, "-o", "-", "--run-folder"], [.. Loan, "--run-folder"]),
        new RefusalCase("no prefix without files", "--no-prefix", [.. Loan, "-o", "-", "--no-prefix"], [.. Loan, "--no-prefix"]),
        new RefusalCase("no tables without files", "--no-tables", [.. Loan, "-o", "-", "--no-tables"], [.. Loan, "--no-tables"]),
        new RefusalCase("yearly rows of a yearly pot", "--yearly", [.. Savings, "--period", "year", "--yearly"], [.. Savings, "--yearly"]),
        new RefusalCase("yearly rows of a yearly loan", "--yearly", [.. Loan, "--period", "year", "--yearly"], [.. Loan, "--yearly"]),
        new RefusalCase("verbose and quiet", "--quiet", [.. Loan, "--verbose", "--quiet"], [.. Loan, "--quiet"]),
        new RefusalCase("a movement and a correlation", "--correlation", [.. SavingsRange, "--runs", "100", "--movement", "independent", "--correlation", "0.5"],
            [.. SavingsRange, "--runs", "100", "--correlation", "0.5"]),
        new RefusalCase("a run folder without a prefix", "--no-prefix", [.. Loan, "--run-folder", "--no-prefix"], [.. Loan, "--run-folder"]),
        new RefusalCase("the settings file without files", "--save-settings", [.. Loan, "-o", "-", "--save-settings"], [.. Loan, "--save-settings"]),
        new RefusalCase("the summary file without files", "--save-summary", [.. Loan, "-o", "-", "--save-summary"], [.. Loan, "--no-tables", "--save-summary"]),
    ];

    [Theory]
    [MemberData(nameof(Cases))]
    public void A_flag_that_would_not_count_is_refused_and_counts_where_it_does(RefusalCase refusal)
    {
        _console.Refusal(refusal.Refused).ShouldContain(refusal.Flag);
        Should.NotThrow(() => _console.SettingsOf(refusal.Accepted));
    }

    [Fact]
    public void The_refusal_says_why_and_what_to_do() =>
        _console.Refusal("mortgage", "350000", "4%", "--income", "65000")
            .ShouldBe("--income only counts when the mortgage is taxed. Add --tax nl, or leave --income out.");

    [Fact]
    public void A_file_and_the_example_are_two_bases_of_which_one_is_given() =>
        _console.Refusal("savings", "--example", "--settings", "savings.json")
            .ShouldBe("--settings and --example both say where the settings start: give one of them.");

    [Fact]
    public void The_plan_shows_its_debts_below_zero_already() =>
        _console.Refusal("plan", "--example", "--negative-debt").ShouldContain("--negative-debt isn't a flag of plan");

    [Fact]
    public void A_yearly_engine_has_no_yearly_rows_to_add_up() =>
        _console.Refusal([.. Pension, "--yearly"]).ShouldContain("--yearly");

    [Theory]
    [InlineData("savings", "10000", "5%", "30", "--inflation", "0%")]
    [InlineData("savings", "10000", "5%", "30", "--runs", "0")]
    [InlineData("savings", "10000", "5%", "30", "--tax", "none")]
    [InlineData("mortgage", "--example", "--income", "70000")]
    [InlineData("pension", "--example", "--state-pension", "20000")]
    [InlineData("loan", "--example", "--start-year", "2026")]
    public void A_value_the_base_already_has_is_fine(params string[] args) => Should.NotThrow(() => _console.SettingsOf(args));

    [Fact]
    public async Task A_refused_command_writes_nothing_and_exits_with_code_2()
    {
        var result = await _console.RunAsync("savings", "10000", "5%", "30", "--runs", "1000");

        result.ExitCode.ShouldBe(ExitCodes.Usage);
        result.Error.ShouldContain("--runs");
        result.Out.ShouldBeEmpty();
        _console.Files().ShouldBeEmpty();
    }
}
