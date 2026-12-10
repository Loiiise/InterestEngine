using InterestEngine.CompoundInterest;

namespace InterestEngine.Runner.Tests;

// The limits against typing errors (SettingsLimits, RateSetting.Highest, ScenarioSettings.MaximumRuns): Check() reports
// them, as the website wants, and Check(limits: false) leaves exactly them out, for a front end such as the console app
// that warns about a long calculation instead. The engines' own rules stay either way; each settings class's tests check
// that with its engine rules, without the limits too.
public class SettingsLimitsTests
{
    /// <summary>Changes to settings without issues that break nothing but a limit, each with the one issue it gives.</summary>
    public static TheoryData<LimitCase> Limits =>
    [
        // Compound interest
        new LimitCase("a pot over more than 100 years", () => new CompoundInterestSettings { Years = 101 }, new("Years", IssueKind.MustBeAtMost, 100m)),
        new LimitCase("a return above 100 %", () => new CompoundInterestSettings { Return = Samples.Between(0.02m, 1.5m) }, new("Return", IssueKind.MustBeAtMost, 1m)),
        new LimitCase("inflation above 100 %", () => new CompoundInterestSettings { Inflation = Samples.Fixed(1.2m) }, new("Inflation", IssueKind.MustBeAtMost, 1m)),
        new LimitCase("a start year before 1900", () => new CompoundInterestSettings { StartYear = 1899 }, new("StartYear", IssueKind.MustBeAtLeast, 1900m)),
        new LimitCase("a start year after 2200", () => new CompoundInterestSettings { StartYear = 2201 }, new("StartYear", IssueKind.MustBeAtMost, 2200m)),
        new LimitCase("more than 100,000 random runs", () => new CompoundInterestSettings { Scenarios = Samples.Runs(100_001) }, new("Scenarios.Runs", IssueKind.MustBeAtMost, 100_000m)),

        // The loan
        new LimitCase("a loan over more than 100 years", () => new LoanSettings { TermInMonths = 1_201 }, new("TermInMonths", IssueKind.MustBeAtMost, 1_200m)),
        new LimitCase("a loan's rate above 100 %", () => new LoanSettings { InterestRate = Samples.Fixed(1.5m) }, new("InterestRate", IssueKind.MustBeAtMost, 1m)),

        // The mortgage
        new LimitCase("a mortgage over more than 50 years", () => new MortgageSettings { TermYears = 51 }, new("TermYears", IssueKind.MustBeAtMost, 50m)),
        new LimitCase("an agreed rate above 100 %", () => new MortgageSettings { InterestRate = 1.5m }, new("InterestRate", IssueKind.MustBeAtMost, 1m)),
        new LimitCase("a follow-up rate above 100 %", () => new MortgageSettings { FollowUpRate = Samples.Between(0.03m, 1.5m) }, new("FollowUpRate", IssueKind.MustBeAtMost, 1m)),
        new LimitCase("a loan part over more than 50 years", () => new MortgageSettings { AdditionalParts = [Part(termYears: 51)] }, new("AdditionalParts[0].TermYears", IssueKind.MustBeAtMost, 50m)),
        new LimitCase("a loan part's rate above 100 %", () => new MortgageSettings { AdditionalParts = [Part(rate: 1.5m)] }, new("AdditionalParts[0].InterestRate", IssueKind.MustBeAtMost, 1m)),
        new LimitCase("an income from before 1900", () => new MortgageSettings { Income = new() { Amount = 65_000m, FromYear = 1899 } }, new("Income.FromYear", IssueKind.MustBeAtLeast, 1900m)),
        new LimitCase("another income until after 2200", () => new MortgageSettings { OtherIncomes = [new() { Amount = 1_000m, UntilYear = 2201 }] }, new("OtherIncomes[0].UntilYear", IssueKind.MustBeAtMost, 2200m)),
        new LimitCase("a state pension year after 2200", () => new MortgageSettings { StatePensionYear = 2201 }, new("StatePensionYear", IssueKind.MustBeAtMost, 2200m)),

        // The pension
        new LimitCase("more than 100 years of saving", () => new PensionSettings { AccumulationYears = 101 }, new("AccumulationYears", IssueKind.MustBeAtMost, 100m)),
        new LimitCase("more than 100 years of payouts", () => new PensionSettings { PayoutYears = 101 }, new("PayoutYears", IssueKind.MustBeAtMost, 100m)),
        new LimitCase("a state pension year before 1900", () => new PensionSettings { StatePensionYear = 1899 }, new("StatePensionYear", IssueKind.MustBeAtLeast, 1900m)),

        // The plan
        new LimitCase("a plan over more than 100 years", () => Plan(plan => plan.Years = 101), new("Years", IssueKind.MustBeAtMost, 100m)),
        new LimitCase("a plan starting before 1900", () => Plan(plan => plan.StartYear = 1899), new("StartYear", IssueKind.MustBeAtLeast, 1900m)),
        new LimitCase("a pot's return above 100 %", () => Plan(plan => plan.Investments().Return = Samples.Between(0.02m, 1.5m)), new("Accounts[1].Return", IssueKind.MustBeAtMost, 1m)),
        new LimitCase("a pension over more than 100 years of saving", () => Plan(plan => plan.Pension().AccumulationYears = 101), new("Accounts[3].AccumulationYears", IssueKind.MustBeAtMost, 100m)),
        new LimitCase("a mortgage of a home to buy over more than 50 years", () => Plan(plan => plan.House().Home.Mortgages[0].TermYears = 51), new("Milestones[1].Home.Mortgages[0].TermYears", IssueKind.MustBeAtMost, 50m)),
        new LimitCase("a real target over more than 100 years", () => Plan(plan => plan.LivingCosts!.RealTarget = new() { MonthlyAmount = 2_000m, Years = 101 }), new("LivingCosts.RealTarget.Years", IssueKind.MustBeAtMost, 100m)),
        new LimitCase("a moment after 2200", () => Plan(plan => plan.OtherExpenses = [new() { Name = "Opvang", MonthlyAmount = 10m, Until = PlanSamples.InYear(2201) }]), new("OtherExpenses[0].Until.Year", IssueKind.MustBeAtMost, 2200m)),
        new LimitCase("a state pension year after 2200", () => Plan(plan => plan.You.StatePensionYear = 2201), new("You.StatePensionYear", IssueKind.MustBeAtMost, 2200m)),
    ];

    [Theory]
    [MemberData(nameof(Limits))]
    public void Check_reports_a_limit(LimitCase limit) => limit.Settings().Check().ShouldBe([limit.Issue]);

    [Theory]
    [MemberData(nameof(Limits))]
    public void Check_without_the_limits_leaves_it_out(LimitCase limit) => limit.Settings().Check(limits: false).ShouldBeEmpty();

    [Fact]
    public void A_rate_without_the_limits_may_be_above_100_percent_but_not_at_minus_100()
    {
        new RateSetting { Minimum = 0.02m, Maximum = 1.5m }.Check("Return", limits: false).ShouldBeEmpty();
        new RateSetting { Minimum = -1m, Maximum = 1.5m }.Check("Return", limits: false)
            .ShouldBe([new SettingsIssue("Return", IssueKind.MustBeAbove, -1m)]);
        new RateSetting { Minimum = 0.5m, Maximum = 0.2m }.Check("Return", limits: false)
            .ShouldBe([new SettingsIssue("Return", IssueKind.MaximumBelowMinimum)]);
    }

    [Fact]
    public void Random_runs_without_the_limits_have_no_maximum_but_need_enough_for_the_bands()
    {
        new ScenarioSettings { IncludeRandomRuns = true, Runs = 1_000_000 }.Check("Scenarios", limits: false).ShouldBeEmpty();
        new ScenarioSettings { IncludeRandomRuns = true, Runs = 99 }.Check("Scenarios", limits: false)
            .ShouldBe([new SettingsIssue("Scenarios.Runs", IssueKind.TooFewRunsForBands, 100m)]);
    }

    [Fact]
    public void The_years_of_an_income_without_the_limits_only_have_to_be_at_least_1()
    {
        new IncomeSetting { Amount = 1m, FromYear = 1850, UntilYear = 2300 }.Check("Income", limits: false).ShouldBeEmpty();
        new IncomeSetting { Amount = 1m, FromYear = 0 }.Check("Income", limits: false)
            .ShouldBe([new SettingsIssue("Income.FromYear", IssueKind.MustBeAtLeast, 1m)]);
        new IncomeSetting { Amount = 1m, FromYear = 2300, UntilYear = 2250 }.Check("Income", limits: false)
            .ShouldBe([new SettingsIssue("Income", IssueKind.YearsReversed)]);
    }

    [Fact]
    public void A_start_year_without_the_limits_only_has_to_be_at_least_1()
    {
        new CompoundInterestSettings { StartYear = 1 }.Check(limits: false).ShouldBeEmpty();
        new CompoundInterestSettings { StartYear = 0 }.Check(limits: false)
            .ShouldBe([new SettingsIssue("StartYear", IssueKind.MustBeAtLeast, 1m)]);
        Plan(plan => plan.StartYear = 0).Check(limits: false).ShouldContain(new SettingsIssue("StartYear", IssueKind.MustBeAtLeast, 1m));
    }

    [Fact]
    public void A_year_before_1_is_one_the_tax_engine_rejects()
    {
        var settings = new CompoundInterestSettings
        {
            Taxed = true,
            StartYear = 0,
            Return = Samples.Fixed(0.05m),
            Inflation = Samples.Fixed(0m),
        };

        Expect.Rejects(() => new CompoundInterestCalculator(settings.ToOptions()).CalculatePeriods(settings.StartingAmount, 12));
    }

    [Fact]
    public void The_runner_checks_the_limits_unless_set() => new RunnerOptions().CheckLimits.ShouldBeTrue();

    [Fact]
    public async Task The_runner_calculates_past_the_limits_when_told_not_to_check_them()
    {
        var settings = new CompoundInterestSettings { Years = 150, Return = Samples.Fixed(0.03m), Inflation = Samples.Fixed(0m) };

        await Should.ThrowAsync<InvalidSettingsException>(() => CompoundInterestRunner.RunAsync(settings, cancellationToken: TestContext.Current.CancellationToken));
        var report = await CompoundInterestRunner.RunAsync(
            settings, options: new RunnerOptions { CheckLimits = false }, cancellationToken: TestContext.Current.CancellationToken);

        report.Scenarios.Average.Count.ShouldBe(1_800);
        report.Scenarios.Average[^1].ClosingBalance.Nominal.ShouldBeGreaterThan(report.Scenarios.Average[^13].ClosingBalance.Nominal);
    }

    [Fact]
    public async Task Without_the_limits_the_runner_still_refuses_what_the_engine_would()
    {
        var settings = new CompoundInterestSettings { Years = 0 };

        var thrown = await Should.ThrowAsync<InvalidSettingsException>(
            () => CompoundInterestRunner.RunAsync(
                settings, options: new RunnerOptions { CheckLimits = false }, cancellationToken: TestContext.Current.CancellationToken));

        thrown.Issues.ShouldContain(new SettingsIssue("Years", IssueKind.MustBeAtLeast, 1m));
    }

    [Fact]
    public async Task A_plan_runs_past_the_limits_too()
    {
        var plan = PlanSamples.Example(years: 101);
        plan.Scenarios = new ScenarioSettings();

        var report = await PlanRunner.RunAsync(
            plan, options: new RunnerOptions { CheckLimits = false }, cancellationToken: TestContext.Current.CancellationToken);

        report.Scenarios.Average.Count.ShouldBe(1_212);
    }

    private static MortgagePartSetting Part(int termYears = 30, decimal rate = 0.035m) =>
        new() { Principal = 50_000m, InterestRate = rate, TermYears = termYears };

    private static PlanSettings Plan(Action<PlanSettings> change)
    {
        var plan = PlanSamples.Example();
        change(plan);
        return plan;
    }
}

/// <summary>One case of a theory about the limits: settings that break nothing but a limit, and the issue it gives.</summary>
public sealed record LimitCase(string Name, Func<IEngineSettings> Settings, SettingsIssue Issue)
{
    public override string ToString() => Name;
}
