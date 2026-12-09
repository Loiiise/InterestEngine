using InterestEngine.Loan;

namespace InterestEngine.ConsoleApp.Tests;

// The settings of the loan: the plain base with the values, each flag, and the website's example.
public class LoanCommandTests : IDisposable
{
    private static readonly string[] Plain = ["loan", "15000", "7.9%", "5"];

    private readonly TestConsole _console = new();

    public void Dispose() => _console.Dispose();

    public static TheoryData<FlagCase<LoanSettings>> Flags =>
    [
        new FlagCase<LoanSettings>("linear", ["--repayment", "linear"], settings => settings.RepaymentType = LoanRepaymentType.Linear),
        new FlagCase<LoanSettings>("interest-only", ["--repayment", "interest-only"], settings => settings.RepaymentType = LoanRepaymentType.InterestOnly),
        new FlagCase<LoanSettings>("a fixed payment", ["--payment", "300"], settings =>
        {
            settings.RepaymentType = LoanRepaymentType.FixedPayment;
            settings.Payment = 300m;
        }),
        new FlagCase<LoanSettings>("a fixed payment, said twice", ["--repayment", "fixed-payment", "--payment", "300"], settings =>
        {
            settings.RepaymentType = LoanRepaymentType.FixedPayment;
            settings.Payment = 300m;
        }),
        new FlagCase<LoanSettings>("paid yearly", ["--period", "year"], settings => settings.Period = Period.Year),
        new FlagCase<LoanSettings>("a nominal rate", ["--rate-convention", "nominal"], settings => settings.RateConvention = AnnualRateConvention.Nominal),
        new FlagCase<LoanSettings>("inflation", ["--inflation", "2%"], settings => settings.Inflation = Expected.Fixed(0.02m)),
        new FlagCase<LoanSettings>("another start year", ["--start-year", "2030"], settings => settings.StartYear = 2030),
        new FlagCase<LoanSettings>("the debt below zero", ["--negative-debt"], _ => { }),
    ];

    [Fact]
    public void The_plain_base_holds_nothing_the_command_does_not_say() =>
        _console.SettingsOf(Plain).ShouldBeSettings(Expected.Loan(15_000m, 0.079m, 60));

    [Theory]
    [InlineData("5")]
    [InlineData("5y")]
    [InlineData("60m")]
    public void The_term_is_years_unless_it_says_months(string term) =>
        _console.SettingsOf<LoanSettings>("loan", "15000", "7.9%", term).TermInMonths.ShouldBe(60);

    [Fact]
    public void The_term_can_be_months_that_are_no_whole_years() =>
        _console.SettingsOf<LoanSettings>("loan", "15000", "7.9%", "18m").TermInMonths.ShouldBe(18);

    [Fact]
    public void The_rate_can_be_a_range()
    {
        var expected = Expected.Loan(15_000m, 0.079m, 60);
        expected.InterestRate = Expected.Range(0.05m, 0.09m);

        _console.SettingsOf("loan", "15000", "5%..9%", "5").ShouldBeSettings(expected);
    }

    [Theory]
    [MemberData(nameof(Flags))]
    public void Each_flag_sets_its_setting(FlagCase<LoanSettings> flag)
    {
        var expected = Expected.Loan(15_000m, 0.079m, 60);
        flag.Change(expected);

        _console.SettingsOf([.. Plain, .. flag.Args]).ShouldBeSettings(expected);
    }

    [Fact]
    public void The_loan_takes_one_inflation_rate() =>
        _console.Refusal([.. Plain, "--inflation", "1%..3%"]).ShouldContain("one inflation rate");

    [Fact]
    public void A_fixed_payment_needs_the_payment() =>
        _console.Refusal([.. Plain, "--repayment", "fixed-payment"]).ShouldContain("--payment");

    [Fact]
    public void The_example_is_the_websites_first_visit() =>
        _console.SettingsOf("loan", "--example").ShouldBeSettings(Expected.Example(new LoanSettings()));
}
