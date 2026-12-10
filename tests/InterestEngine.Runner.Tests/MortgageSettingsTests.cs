using InterestEngine.Mortgage;

namespace InterestEngine.Runner.Tests;

// The settings of the mortgage page: the defaults, the options they give, and the checks.
public class MortgageSettingsTests
{
    public static TheoryData<CheckCase<MortgageSettings>> Checks =>
    [
        new CheckCase<MortgageSettings>("nothing borrowed", s => s.Amount = 0m, new("Amount", IssueKind.MustBeAbove, 0m)),
        new CheckCase<MortgageSettings>("an agreed rate at -100 %", s => s.InterestRate = -1m, new("InterestRate", IssueKind.MustBeAbove, -1m)),
        new CheckCase<MortgageSettings>("an agreed rate above 100 %", s => s.InterestRate = 1.5m, new("InterestRate", IssueKind.MustBeAtMost, RateSetting.Highest)),
        new CheckCase<MortgageSettings>("no term", s => s.TermYears = 0, new("TermYears", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<MortgageSettings>("a term too long", s => s.TermYears = SettingsLimits.MaximumMortgageYears + 1, new("TermYears", IssueKind.MustBeAtMost, SettingsLimits.MaximumMortgageYears)),
        new CheckCase<MortgageSettings>("a fixed-rate period of no months", s => s.FixedRateMonths = 0, new("FixedRateMonths", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<MortgageSettings>("negative deduction months", s => s.InterestDeductionMonths = -1, new("InterestDeductionMonths", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<MortgageSettings>("a part that borrows nothing", s => s.AdditionalParts = [new() { Principal = 0m, InterestRate = 0.04m }], new("AdditionalParts[0].Principal", IssueKind.MustBeAbove, 0m)),
        new CheckCase<MortgageSettings>("a part at -100 %", s => s.AdditionalParts = [new() { Principal = 1_000m, InterestRate = -1m }], new("AdditionalParts[0].InterestRate", IssueKind.MustBeAbove, -1m)),
        new CheckCase<MortgageSettings>("a part without a term", s => s.AdditionalParts = [new() { Principal = 1_000m, TermYears = 0 }], new("AdditionalParts[0].TermYears", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<MortgageSettings>("a part with a fixed-rate period of no months", s => s.AdditionalParts = [new() { Principal = 1_000m, FixedRateMonths = 0 }], new("AdditionalParts[0].FixedRateMonths", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<MortgageSettings>("a part with negative deduction months", s => s.AdditionalParts = [new() { Principal = 1_000m, InterestDeductionMonths = -1 }], new("AdditionalParts[0].InterestDeductionMonths", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<MortgageSettings>("a part with a repayment type that isn't defined", s => s.AdditionalParts = [new() { Principal = 1_000m, RepaymentType = (MortgageRepaymentType)9 }], new("AdditionalParts[0].RepaymentType", IssueKind.NotDefined)),
        new CheckCase<MortgageSettings>("parts that borrow more than the mortgage", s => s.AdditionalParts = [new() { Principal = 300_000m }, new() { Principal = 60_000m }], new("AdditionalParts", IssueKind.PartsExceedAmount)),
        new CheckCase<MortgageSettings>("a follow-up rate at -100 %", s => s.FollowUpRate = Samples.Between(-1m, 0.05m), new("FollowUpRate", IssueKind.MustBeAbove, -1m)),
        new CheckCase<MortgageSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m), new("Inflation", IssueKind.MaximumBelowMinimum)),
        new CheckCase<MortgageSettings>("a negative home value", s => s.HomeValue = -1m, new("HomeValue", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<MortgageSettings>("a home value linked to more than all of inflation", s => s.HomeValueGrowth = new() { Kind = GrowthKind.Custom, InflationLinkage = 2m }, new("HomeValueGrowth.InflationLinkage", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<MortgageSettings>("a negative income", s => s.Income.Amount = -1m, new("Income.Amount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<MortgageSettings>("a negative other income", s => s.OtherIncomes = [new() { Amount = -1m }], new("OtherIncomes[0].Amount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<MortgageSettings>("a state pension year too early", s => s.StatePensionYear = SettingsLimits.FirstYear - 1, new("StatePensionYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<MortgageSettings>("a repayment type that isn't defined", s => s.RepaymentType = (MortgageRepaymentType)9, new("RepaymentType", IssueKind.NotDefined)),
        new CheckCase<MortgageSettings>("a convention that isn't defined", s => s.RateConvention = (AnnualRateConvention)9, new("RateConvention", IssueKind.NotDefined)),
        new CheckCase<MortgageSettings>("a custom persistence above one", s => s.Scenarios = new() { IncludeRandomRuns = true, Movement = MovementKind.Custom, Persistence = 2m }, new("Scenarios.Persistence", IssueKind.MustBeAtMost, 1m)),
        new CheckCase<MortgageSettings>("tax rules that break a rule", s => s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m, new("TaxRules.IncomeTax[0].Brackets[1].Rate", IssueKind.MustBeAtMost, 1m)),
    ];

    public static TheoryData<RuleCase<MortgageSettings>> EngineRules =>
    [
        new RuleCase<MortgageSettings>("an agreed rate at -100 %", s => s.InterestRate = -1m),
        new RuleCase<MortgageSettings>("no term", s => s.TermYears = 0),
        new RuleCase<MortgageSettings>("a fixed-rate period of no months", s => s.FixedRateMonths = 0),
        new RuleCase<MortgageSettings>("negative deduction months", s => s.InterestDeductionMonths = -1),
        new RuleCase<MortgageSettings>("a part that borrows nothing", s => s.AdditionalParts = [new() { Principal = 0m, InterestRate = 0.04m }]),
        new RuleCase<MortgageSettings>("a part at -100 %", s => s.AdditionalParts = [new() { Principal = 1_000m, InterestRate = -1m }]),
        new RuleCase<MortgageSettings>("a part without a term", s => s.AdditionalParts = [new() { Principal = 1_000m, TermYears = 0 }]),
        new RuleCase<MortgageSettings>("a part with a fixed-rate period of no months", s => s.AdditionalParts = [new() { Principal = 1_000m, FixedRateMonths = 0 }]),
        new RuleCase<MortgageSettings>("a part with negative deduction months", s => s.AdditionalParts = [new() { Principal = 1_000m, InterestDeductionMonths = -1 }]),
        new RuleCase<MortgageSettings>("a part with a repayment type that isn't defined", s => s.AdditionalParts = [new() { Principal = 1_000m, RepaymentType = (MortgageRepaymentType)9 }]),
        new RuleCase<MortgageSettings>("parts that borrow more than the mortgage", s => s.AdditionalParts = [new() { Principal = 300_000m }, new() { Principal = 60_000m }]),
        new RuleCase<MortgageSettings>("a follow-up rate at -100 %", s => s.FollowUpRate = Samples.Between(-1m, 0.05m)),
        new RuleCase<MortgageSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m)),
        new RuleCase<MortgageSettings>("a negative home value", s => s.HomeValue = -1m),
        new RuleCase<MortgageSettings>("a home value linked to more than all of inflation", s => s.HomeValueGrowth = new() { Kind = GrowthKind.Custom, InflationLinkage = 2m }),
        new RuleCase<MortgageSettings>("a negative income", s => s.Income.Amount = -1m),
        new RuleCase<MortgageSettings>("a state pension year before year 1", s => s.StatePensionYear = 0),
        new RuleCase<MortgageSettings>("a repayment type that isn't defined", s => s.RepaymentType = (MortgageRepaymentType)9),
        new RuleCase<MortgageSettings>("a convention that isn't defined", s => s.RateConvention = (AnnualRateConvention)9),
        new RuleCase<MortgageSettings>("tax rules that break a rule", s => s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m),
    ];

    [Fact]
    public void The_defaults_are_the_pages_example()
    {
        var settings = new MortgageSettings();

        settings.Engine.ShouldBe(EngineKind.Mortgage);
        settings.Amount.ShouldBe(350_000m);
        settings.RepaymentType.ShouldBe(MortgageRepaymentType.Annuity);
        settings.InterestRate.ShouldBe(0.04m);
        settings.FixedRateMonths.ShouldBe(120);
        settings.TermYears.ShouldBe(30);
        settings.AdditionalParts.ShouldBeEmpty();
        var followUp = settings.FollowUpRate.ShouldNotBeNull();
        (followUp.Minimum, followUp.Maximum).ShouldBe((0.03m, 0.06m));
        settings.HomeValue.ShouldBe(400_000m);
        settings.HomeValueGrowth.Kind.ShouldBe(GrowthKind.FollowsInflation);
        settings.Taxed.ShouldBeTrue();
        settings.Income.Amount.ShouldBe(65_000m);
        settings.StatePensionYear.ShouldBeNull();
    }

    [Fact]
    public void The_defaults_match_the_engines_defaults()
    {
        var settings = new MortgageSettings();
        var engine = new MortgageOptions { RepaymentType = MortgageRepaymentType.Annuity, AnnualInterestRate = 0.04m };

        settings.RateConvention.ShouldBe(engine.InterestRateConvention);
        (settings.TermYears * 12).ShouldBe(engine.TermInMonths);
        settings.InterestDeductionMonths.ShouldBe(engine.InterestDeductionMonths);
        settings.HomeValueGrowth.ToIndexation().ShouldBe(engine.HomeValueIndexation);
        new MortgagePartSetting().TermYears.ShouldBe(new MortgagePart { Principal = 1m, RepaymentType = MortgageRepaymentType.Annuity, AnnualInterestRate = 0m }.TermInMonths / 12);
    }

    [Fact]
    public void The_defaults_have_no_issues() => new MortgageSettings().Check().ShouldBeEmpty();

    [Fact]
    public void Every_setting_lands_in_its_option()
    {
        var options = new MortgageSettings
        {
            RepaymentType = MortgageRepaymentType.Linear,
            InterestRate = 0.035m,
            FixedRateMonths = 60,
            TermYears = 25,
            InterestDeductionMonths = 240,
            FollowUpRate = Samples.Fixed(0.045m),
            HomeValue = 380_000m,
            HomeValueGrowth = new() { Kind = GrowthKind.Stays },
            Inflation = Samples.Between(0.01m, 0.04m),
            RateConvention = AnnualRateConvention.Effective,
        }.ToOptions();

        options.RepaymentType.ShouldBe(MortgageRepaymentType.Linear);
        options.AnnualInterestRate.ShouldBe(0.035m);
        options.FixedRatePeriodInMonths.ShouldBe(60);
        options.TermInMonths.ShouldBe(300);
        options.InterestDeductionMonths.ShouldBe(240);
        options.FollowUpAnnualInterestRate.ShouldBe(Rate.Fixed(0.045m));
        options.HomeValue.ShouldBe(380_000m);
        options.HomeValueIndexation.ShouldBe(Indexation.None);
        options.AnnualInflationRate.ShouldBe(Rate.Range(0.01m, 0.04m));
        options.InterestRateConvention.ShouldBe(AnnualRateConvention.Effective);
        options.Currency.ShouldBe(Currency.EUR);
    }

    [Fact]
    public void Without_a_follow_up_rate_each_part_is_fixed_again_at_its_own_rate() =>
        new MortgageSettings { FollowUpRate = null }.ToOptions().FollowUpAnnualInterestRate.ShouldBeNull();

    [Fact]
    public void Every_additional_part_lands_in_the_options()
    {
        var options = new MortgageSettings
        {
            AdditionalParts =
            [
                new()
                {
                    Principal = 50_000m,
                    RepaymentType = MortgageRepaymentType.InterestOnly,
                    InterestRate = 0.045m,
                    TermYears = 20,
                    FixedRateMonths = 120,
                    InterestDeductionMonths = 0,
                },
            ],
        }.ToOptions();

        options.AdditionalParts.ShouldBe([new MortgagePart
        {
            Principal = 50_000m,
            RepaymentType = MortgageRepaymentType.InterestOnly,
            AnnualInterestRate = 0.045m,
            TermInMonths = 240,
            FixedRatePeriodInMonths = 120,
            InterestDeductionMonths = 0,
        }]);
    }

    [Fact]
    public void A_taxed_mortgage_settles_against_the_income_and_the_other_incomes()
    {
        var settings = new MortgageSettings
        {
            StartYear = 2028,
            Income = new() { Amount = 70_000m, UntilYear = 2050 },
            OtherIncomes = [new() { Amount = 5_000m, Growth = new() { Kind = GrowthKind.Stays } }],
            StatePensionYear = 2055,
        };

        var taxation = settings.ToOptions().Taxation.ShouldNotBeNull();

        taxation.System.ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
        taxation.StartYear.ShouldBe(2028);
        taxation.Income.ShouldBe([
            new Income { Amount = 70_000m, UntilYear = 2050 },
            new Income { Amount = 5_000m, Indexation = Indexation.None },
        ]);
        taxation.StatePensionYear.ShouldBe(2055);
        taxation.PensionAccrual.ShouldBe(0m);
    }

    [Fact]
    public void An_untaxed_mortgage_has_no_taxation() => new MortgageSettings { Taxed = false }.ToOptions().Taxation.ShouldBeNull();

    [Fact]
    public void It_calculates_the_longest_term_in_months()
    {
        new MortgageSettings { TermYears = 30 }.PeriodsToCalculate().ShouldBe(360);
        new MortgageSettings { TermYears = 20, AdditionalParts = [new() { Principal = 1_000m, TermYears = 25 }] }
            .PeriodsToCalculate().ShouldBe(300);
    }

    [Fact]
    public void It_has_ranges_only_when_the_follow_up_rate_or_inflation_is_a_range()
    {
        new MortgageSettings().HasRanges().ShouldBeTrue();
        new MortgageSettings { FollowUpRate = Samples.Fixed(0.05m) }.HasRanges().ShouldBeTrue();
        new MortgageSettings { Inflation = Samples.Fixed(0.02m) }.HasRanges().ShouldBeTrue();
        Samples.FixedMortgage().HasRanges().ShouldBeFalse();
    }

    [Fact]
    public void It_is_taxed_only_when_the_deduction_is_on()
    {
        new MortgageSettings().IsTaxed().ShouldBeTrue();
        new MortgageSettings { Taxed = false }.IsTaxed().ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<MortgageSettings> check)
    {
        var settings = new MortgageSettings();
        check.Change(settings);

        settings.Check().ShouldContain(check.Issue);
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_without_the_limits_too(RuleCase<MortgageSettings> rule)
    {
        var settings = new MortgageSettings { TermYears = 1, Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check(limits: false).ShouldNotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_by_a_check_first(RuleCase<MortgageSettings> rule)
    {
        var settings = new MortgageSettings { TermYears = 1, Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check().ShouldNotBeEmpty();
        Expect.Rejects(() =>
            new ScenarioMortgageCalculator(settings.ToOptions(), settings.Scenarios.ToRandomSource(), settings.Scenarios.ToRandomOptions())
                .CalculatePeriods(settings.Amount, 12));
    }

    [Fact]
    public void Parts_that_borrow_exactly_the_amount_are_fine() =>
        new MortgageSettings { Amount = 100_000m, AdditionalParts = [new() { Principal = 100_000m, InterestRate = 0.04m }] }
            .Check().ShouldBeEmpty();

    [Fact]
    public void Untaxed_the_incomes_are_not_checked() =>
        new MortgageSettings { Taxed = false, Income = new() { Amount = -1m }, StatePensionYear = 0, TaxRules = new TaxSystemData { IncomeTax = null! } }
            .Check().ShouldBeEmpty();
}
