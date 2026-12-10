using InterestEngine.Loan;

namespace InterestEngine.Runner.Tests;

// The settings of the loan page: the defaults, the options they give, and the checks.
public class LoanSettingsTests
{
    public static TheoryData<CheckCase<LoanSettings>> Checks =>
    [
        new CheckCase<LoanSettings>("nothing borrowed", s => s.Amount = 0m, new("Amount", IssueKind.MustBeAbove, 0m)),
        new CheckCase<LoanSettings>("no term", s => s.TermInMonths = 0, new("TermInMonths", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<LoanSettings>("a term too long", s => s.TermInMonths = SettingsLimits.MaximumYears * 12 + 1, new("TermInMonths", IssueKind.MustBeAtMost, SettingsLimits.MaximumYears * 12)),
        new CheckCase<LoanSettings>("a yearly loan with a term of part of a year", s => { s.Period = Period.Year; s.TermInMonths = 18; }, new("TermInMonths", IssueKind.MustBeWholeYears)),
        new CheckCase<LoanSettings>("a fixed payment without a payment", s => { s.RepaymentType = LoanRepaymentType.FixedPayment; s.Payment = null; }, new("Payment", IssueKind.Required)),
        new CheckCase<LoanSettings>("a fixed payment of nothing", s => { s.RepaymentType = LoanRepaymentType.FixedPayment; s.Payment = 0m; }, new("Payment", IssueKind.MustBeAbove, 0m)),
        new CheckCase<LoanSettings>("a rate at -100 %", s => s.InterestRate = Samples.Fixed(-1m), new("InterestRate", IssueKind.MustBeAbove, -1m)),
        new CheckCase<LoanSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m), new("Inflation", IssueKind.MaximumBelowMinimum)),
        new CheckCase<LoanSettings>("a repayment type that isn't defined", s => s.RepaymentType = (LoanRepaymentType)9, new("RepaymentType", IssueKind.NotDefined)),
        new CheckCase<LoanSettings>("a period that isn't defined", s => s.Period = (Period)9, new("Period", IssueKind.NotDefined)),
        new CheckCase<LoanSettings>("a convention that isn't defined", s => s.RateConvention = (AnnualRateConvention)9, new("RateConvention", IssueKind.NotDefined)),
        new CheckCase<LoanSettings>("a start year too early", s => s.StartYear = SettingsLimits.FirstYear - 1, new("StartYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<LoanSettings>("too many runs", s => s.Scenarios = Samples.Runs(ScenarioSettings.MaximumRuns + 1), new("Scenarios.Runs", IssueKind.MustBeAtMost, ScenarioSettings.MaximumRuns)),
    ];

    public static TheoryData<RuleCase<LoanSettings>> EngineRules =>
    [
        new RuleCase<LoanSettings>("no term", s => s.TermInMonths = 0),
        new RuleCase<LoanSettings>("a fixed payment without a payment", s => { s.RepaymentType = LoanRepaymentType.FixedPayment; s.Payment = null; }),
        new RuleCase<LoanSettings>("a fixed payment of nothing", s => { s.RepaymentType = LoanRepaymentType.FixedPayment; s.Payment = 0m; }),
        new RuleCase<LoanSettings>("a rate at -100 %", s => s.InterestRate = Samples.Fixed(-1m)),
        new RuleCase<LoanSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m)),
        new RuleCase<LoanSettings>("a repayment type that isn't defined", s => s.RepaymentType = (LoanRepaymentType)9),
        new RuleCase<LoanSettings>("a period that isn't defined", s => s.Period = (Period)9),
        new RuleCase<LoanSettings>("a convention that isn't defined", s => s.RateConvention = (AnnualRateConvention)9),
    ];

    [Fact]
    public void The_defaults_are_the_pages_example()
    {
        var settings = new LoanSettings();

        settings.Engine.ShouldBe(EngineKind.Loan);
        settings.Amount.ShouldBe(15_000m);
        (settings.InterestRate.Minimum, settings.InterestRate.Maximum).ShouldBe((0.079m, 0.079m));
        settings.TermInMonths.ShouldBe(60);
        settings.RepaymentType.ShouldBe(LoanRepaymentType.Annuity);
        settings.Payment.ShouldBeNull();
        settings.Period.ShouldBe(Period.Month);
        settings.StartYear.ShouldBe(2026);
    }

    [Fact]
    public void The_defaults_match_the_engines_defaults()
    {
        var settings = new LoanSettings();
        var engine = new LoanOptions { Period = Period.Month, AnnualInterestRate = Rate.Fixed(0m) };

        settings.RateConvention.ShouldBe(engine.InterestRateConvention);
        settings.RepaymentType.ShouldBe(engine.RepaymentType);
        settings.Currency.ShouldBe(engine.Currency);
    }

    [Fact]
    public void The_defaults_have_no_issues() => new LoanSettings().Check().ShouldBeEmpty();

    [Fact]
    public void Every_setting_lands_in_its_option()
    {
        var options = new LoanSettings
        {
            InterestRate = Samples.Between(0.05m, 0.09m),
            Inflation = Samples.Fixed(0.03m),
            RepaymentType = LoanRepaymentType.Linear,
            TermInMonths = 48,
            RateConvention = AnnualRateConvention.Nominal,
        }.ToOptions();

        options.Period.ShouldBe(Period.Month);
        options.AnnualInterestRate.ShouldBe(Rate.Range(0.05m, 0.09m));
        options.AnnualInflationRate.ShouldBe(Rate.Fixed(0.03m));
        options.RepaymentType.ShouldBe(LoanRepaymentType.Linear);
        options.TermInPeriods.ShouldBe(48);
        options.Payment.ShouldBeNull();
        options.InterestRateConvention.ShouldBe(AnnualRateConvention.Nominal);
        options.Currency.ShouldBe(Currency.EUR);
    }

    [Fact]
    public void A_yearly_loan_has_its_term_in_years()
    {
        var settings = new LoanSettings { Period = Period.Year, TermInMonths = 60 };

        settings.ToOptions().TermInPeriods.ShouldBe(5);
        settings.PeriodsToCalculate().ShouldBe(5);
    }

    [Fact]
    public void A_fixed_payment_loan_has_its_payment_and_runs_until_it_is_paid_off()
    {
        var settings = new LoanSettings { RepaymentType = LoanRepaymentType.FixedPayment, Payment = 400m, TermInMonths = 72 };

        var options = settings.ToOptions();

        options.Payment.ShouldBe(400m);
        options.TermInPeriods.ShouldBeNull();
        settings.PeriodsToCalculate().ShouldBe(72);
    }

    [Fact]
    public void A_payment_is_left_out_for_the_other_repayment_types() =>
        new LoanSettings { RepaymentType = LoanRepaymentType.Annuity, Payment = 400m }.ToOptions().Payment.ShouldBeNull();

    [Fact]
    public void A_monthly_loan_calculates_its_term_in_months() => new LoanSettings { TermInMonths = 60 }.PeriodsToCalculate().ShouldBe(60);

    [Fact]
    public void It_has_ranges_only_when_a_rate_is_a_range()
    {
        new LoanSettings().HasRanges().ShouldBeFalse();
        Samples.RangedLoan().HasRanges().ShouldBeTrue();
        new LoanSettings { Inflation = Samples.Between(0.01m, 0.03m) }.HasRanges().ShouldBeTrue();
    }

    [Fact]
    public void A_loan_is_never_taxed() => new LoanSettings().IsTaxed().ShouldBeFalse();

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<LoanSettings> check)
    {
        var settings = new LoanSettings();
        check.Change(settings);

        settings.Check().ShouldContain(check.Issue);
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_without_the_limits_too(RuleCase<LoanSettings> rule)
    {
        var settings = new LoanSettings { Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check(limits: false).ShouldNotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_by_a_check_first(RuleCase<LoanSettings> rule)
    {
        var settings = new LoanSettings { Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check().ShouldNotBeEmpty();
        Expect.Rejects(() =>
            new ScenarioLoanCalculator(settings.ToOptions(), settings.Scenarios.ToRandomSource(), settings.Scenarios.ToRandomOptions())
                .CalculatePeriods(settings.Amount, Math.Max(1, settings.TermInMonths)));
    }

    [Fact]
    public void The_payment_is_only_checked_for_a_fixed_payment_loan() =>
        new LoanSettings { RepaymentType = LoanRepaymentType.Annuity, Payment = -5m }.Check().ShouldBeEmpty();
}
