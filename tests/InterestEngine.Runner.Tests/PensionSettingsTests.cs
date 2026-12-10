using InterestEngine.Pension;

namespace InterestEngine.Runner.Tests;

// The settings of the pension page: the defaults, the options they give, and the checks.
public class PensionSettingsTests
{
    public static TheoryData<CheckCase<PensionSettings>> Checks =>
    [
        new CheckCase<PensionSettings>("a negative contribution", s => s.Contribution = -1m, new("Contribution", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PensionSettings>("negative years of saving", s => s.AccumulationYears = -1, new("AccumulationYears", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PensionSettings>("too many years of saving", s => s.AccumulationYears = SettingsLimits.MaximumYears + 1, new("AccumulationYears", IssueKind.MustBeAtMost, SettingsLimits.MaximumYears)),
        new CheckCase<PensionSettings>("no years of payouts", s => s.PayoutYears = 0, new("PayoutYears", IssueKind.MustBeAtLeast, 1m)),
        new CheckCase<PensionSettings>("too many years of payouts", s => s.PayoutYears = SettingsLimits.MaximumYears + 1, new("PayoutYears", IssueKind.MustBeAtMost, SettingsLimits.MaximumYears)),
        new CheckCase<PensionSettings>("a negative starting capital", s => s.StartingCapital = -1m, new("StartingCapital", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PensionSettings>("a return at -100 %", s => s.Return = Samples.Between(-1m, 0.05m), new("Return", IssueKind.MustBeAbove, -1m)),
        new CheckCase<PensionSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m), new("Inflation", IssueKind.MaximumBelowMinimum)),
        new CheckCase<PensionSettings>("a custom increase at -100 %", s => s.ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = -1m }, new("ContributionGrowth.AnnualIncrease", IssueKind.MustBeAbove, -1m)),
        new CheckCase<PensionSettings>("a negative salary", s => s.Salary = -1m, new("Salary", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PensionSettings>("a negative state pension", s => s.StatePension = -1m, new("StatePension", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PensionSettings>("a state pension year too late", s => s.StatePensionYear = SettingsLimits.LastYear + 1, new("StatePensionYear", IssueKind.MustBeAtMost, SettingsLimits.LastYear)),
        new CheckCase<PensionSettings>("a negative pension accrual", s => s.PensionAccrual = -1m, new("PensionAccrual", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PensionSettings>("a negative other income", s => s.OtherIncomes = [new() { Amount = -1m }], new("OtherIncomes[0].Amount", IssueKind.MustBeAtLeast, 0m)),
        new CheckCase<PensionSettings>("an asset class that isn't defined", s => s.AlternativeAssetClass = (AssetClass)9, new("AlternativeAssetClass", IssueKind.NotDefined)),
        new CheckCase<PensionSettings>("a start year too early", s => s.StartYear = SettingsLimits.FirstYear - 1, new("StartYear", IssueKind.MustBeAtLeast, SettingsLimits.FirstYear)),
        new CheckCase<PensionSettings>("tax rules that break a rule", s => s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m, new("TaxRules.IncomeTax[0].Brackets[1].Rate", IssueKind.MustBeAtMost, 1m)),
    ];

    public static TheoryData<RuleCase<PensionSettings>> EngineRules =>
    [
        new RuleCase<PensionSettings>("a negative contribution", s => s.Contribution = -1m),
        new RuleCase<PensionSettings>("negative years of saving", s => s.AccumulationYears = -1),
        new RuleCase<PensionSettings>("no years of payouts", s => s.PayoutYears = 0),
        new RuleCase<PensionSettings>("a negative starting capital", s => s.StartingCapital = -1m),
        new RuleCase<PensionSettings>("a return at -100 %", s => s.Return = Samples.Between(-1m, 0.05m)),
        new RuleCase<PensionSettings>("an inflation range upside down", s => s.Inflation = Samples.Between(0.03m, 0.01m)),
        new RuleCase<PensionSettings>("a custom increase at -100 %", s => s.ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = -1m }),
        new RuleCase<PensionSettings>("a custom linkage above one", s => s.ContributionGrowth = new() { Kind = GrowthKind.Custom, InflationLinkage = 2m }),
        new RuleCase<PensionSettings>("a negative salary", s => s.Salary = -1m),
        new RuleCase<PensionSettings>("a negative pension accrual", s => s.PensionAccrual = -1m),
        new RuleCase<PensionSettings>("a state pension year before year 1", s => s.StatePensionYear = 0),
        new RuleCase<PensionSettings>("an asset class that isn't defined", s => s.AlternativeAssetClass = (AssetClass)9),
        new RuleCase<PensionSettings>("tax rules that break a rule", s => s.TaxRules.IncomeTax[0].Brackets[1].Rate = 1.5m),
    ];

    [Fact]
    public void The_defaults_are_the_pages_example()
    {
        var settings = new PensionSettings();

        settings.Engine.ShouldBe(EngineKind.Pension);
        settings.Contribution.ShouldBe(5_000m);
        settings.AccumulationYears.ShouldBe(25);
        settings.PayoutYears.ShouldBe(20);
        settings.Salary.ShouldBe(60_000m);
        (settings.Return.Minimum, settings.Return.Maximum).ShouldBe((0.02m, 0.08m));
        settings.ContributionGrowth.Kind.ShouldBe(GrowthKind.FollowsInflation);
        settings.StatePension.ShouldBe(19_500m);
        settings.StatePensionYear.ShouldBeNull();
        settings.Taxed.ShouldBeTrue();
        settings.StartingCapital.ShouldBe(0m);
        settings.StartYear.ShouldBe(2026);
    }

    [Fact]
    public void The_defaults_match_the_engines_defaults()
    {
        var engine = new PensionOptions { AnnualInterestRate = Rate.Fixed(0m), AccumulationYears = 0, PayoutYears = 1 };

        new PensionSettings().AlternativeAssetClass.ShouldBe(engine.AlternativeAssetClass);
        new PensionSettings().Currency.ShouldBe(engine.Currency);
    }

    [Fact]
    public void The_defaults_have_no_issues() => new PensionSettings().Check().ShouldBeEmpty();

    [Fact]
    public void One_retires_after_the_years_of_saving() => new PensionSettings().RetirementYear().ShouldBe(2051);

    [Fact]
    public void Every_setting_lands_in_its_option()
    {
        var options = new PensionSettings
        {
            Contribution = 3_000m,
            AccumulationYears = 10,
            PayoutYears = 15,
            Return = Samples.Between(0.01m, 0.06m),
            Inflation = Samples.Fixed(0.02m),
            ContributionGrowth = new() { Kind = GrowthKind.Custom, AnnualIncrease = 0.01m, InflationLinkage = 0.5m },
            AlternativeAssetClass = AssetClass.Savings,
        }.ToOptions();

        options.Contribution.ShouldBe(3_000m);
        options.AccumulationYears.ShouldBe(10);
        options.PayoutYears.ShouldBe(15);
        options.AnnualInterestRate.ShouldBe(Rate.Range(0.01m, 0.06m));
        options.AnnualInflationRate.ShouldBe(Rate.Fixed(0.02m));
        options.AnnualContributionIncrease.ShouldBe(0.01m);
        options.ContributionInflationLinkage.ShouldBe(0.5m);
        options.AlternativeAssetClass.ShouldBe(AssetClass.Savings);
        options.Currency.ShouldBe(Currency.EUR);
    }

    [Fact]
    public void The_salary_ends_at_retirement_and_the_state_pension_starts_then()
    {
        var taxation = new PensionSettings().ToOptions().Taxation.ShouldNotBeNull();

        taxation.System.ShouldHaveTheRulesOf(TaxSystemPresets.Newest(Country.Netherlands));
        taxation.StartYear.ShouldBe(2026);
        taxation.Income.ShouldBe([
            new Income { Amount = 60_000m, UntilYear = 2050 },
            new Income { Amount = 19_500m, FromYear = 2051 },
        ]);
        taxation.StatePensionYear.ShouldBe(2051);
        taxation.PensionAccrual.ShouldBe(0m);
    }

    [Fact]
    public void A_state_pension_year_of_ones_own_moves_the_state_pension_and_the_tax_rates()
    {
        var settings = new PensionSettings
        {
            StatePensionYear = 2053,
            PensionAccrual = 1_200m,
            OtherIncomes = [new() { Amount = 2_000m, FromYear = 2051 }],
        };

        var taxation = settings.ToOptions().Taxation.ShouldNotBeNull();

        taxation.Income.ShouldBe([
            new Income { Amount = 60_000m, UntilYear = 2050 },
            new Income { Amount = 19_500m, FromYear = 2053 },
            new Income { Amount = 2_000m, FromYear = 2051 },
        ]);
        taxation.StatePensionYear.ShouldBe(2053);
        taxation.PensionAccrual.ShouldBe(1_200m);
    }

    [Fact]
    public void An_untaxed_pension_has_no_taxation() => new PensionSettings { Taxed = false }.ToOptions().Taxation.ShouldBeNull();

    [Fact]
    public void It_calculates_the_years_of_saving_and_of_payouts() => new PensionSettings().PeriodsToCalculate().ShouldBe(45);

    [Fact]
    public void It_has_ranges_when_the_return_or_inflation_is_a_range()
    {
        new PensionSettings().HasRanges().ShouldBeTrue();
        Samples.FixedPension().HasRanges().ShouldBeFalse();
    }

    [Fact]
    public void It_is_taxed_only_when_the_tax_treatment_is_on()
    {
        new PensionSettings().IsTaxed().ShouldBeTrue();
        new PensionSettings { Taxed = false }.IsTaxed().ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(Checks))]
    public void Check_reports_a_setting_that_breaks_a_rule(CheckCase<PensionSettings> check)
    {
        var settings = new PensionSettings();
        check.Change(settings);

        settings.Check().ShouldContain(check.Issue);
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_without_the_limits_too(RuleCase<PensionSettings> rule)
    {
        var settings = new PensionSettings { AccumulationYears = 2, PayoutYears = 2, Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check(limits: false).ShouldNotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(EngineRules))]
    public void Every_rule_of_the_engine_is_caught_by_a_check_first(RuleCase<PensionSettings> rule)
    {
        var settings = new PensionSettings { AccumulationYears = 2, PayoutYears = 2, Scenarios = Samples.Runs(100) };
        rule.Change(settings);

        settings.Check().ShouldNotBeEmpty();
        Expect.Rejects(() =>
            new ScenarioPensionCalculator(settings.ToOptions(), settings.Scenarios.ToRandomSource(), settings.Scenarios.ToRandomOptions())
                .CalculatePeriods(settings.StartingCapital, 4));
    }

    [Fact]
    public void Untaxed_the_incomes_are_not_checked() =>
        new PensionSettings { Taxed = false, Salary = -1m, StatePension = -1m, PensionAccrual = -1m, StatePensionYear = 0 }
            .Check().ShouldBeEmpty();
}
