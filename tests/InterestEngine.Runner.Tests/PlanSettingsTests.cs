using InterestEngine.Loan;
using InterestEngine.Mortgage;

namespace InterestEngine.Runner.Tests;

// The settings of the plan page: an empty plan, the docs' example, what it calculates, and JSON.
public class PlanSettingsTests
{
    [Fact]
    public void A_new_plan_is_empty_but_for_the_basics()
    {
        var plan = new PlanSettings();

        plan.Engine.ShouldBe(EngineKind.Plan);
        plan.Version.ShouldBe(RunnerJson.CurrentVersion);
        plan.StartYear.ShouldBe(2026);
        plan.Years.ShouldBe(40);
        plan.StartingCash.ShouldBe(0m);
        (plan.Inflation.Minimum, plan.Inflation.Maximum).ShouldBe((0.01m, 0.03m));
        plan.Currency.ShouldBe(Currency.EUR);
        plan.Scenarios.IncludeRandomRuns.ShouldBeFalse();
        plan.Scenarios.Runs.ShouldBe(PlanSettings.DefaultRuns);
        plan.Scenarios.Seed.ShouldBe(ScenarioSettings.DefaultSeed);
        plan.Cash.InterestRate.Maximum.ShouldBe(0m);
        plan.Cash.Reserve.ShouldBe(0m);
        plan.Cash.AssetClass.ShouldBeNull();
        plan.Taxed.ShouldBeTrue();
        plan.You.Incomes.ShouldBeEmpty();
        plan.Partner.ShouldBeNull();
        plan.NetIncomeFromTaxation.ShouldBeFalse();
        plan.Incomes.ShouldBeEmpty();
        plan.Rent.ShouldBeNull();
        plan.LivingCosts.ShouldBeNull();
        plan.OtherExpenses.ShouldBeEmpty();
        plan.Accounts.ShouldBeEmpty();
        plan.Homes.ShouldBeEmpty();
        plan.Milestones.ShouldBeEmpty();
        plan.Rules.ShouldBeEmpty();
        plan.Withdrawals.ShouldBeEmpty();
    }

    [Fact]
    public void A_plan_takes_200_runs_unless_set() => PlanSettings.DefaultRuns.ShouldBe(200);

    [Fact]
    public void An_empty_plan_has_no_issues() => new PlanSettings().Check().ShouldBeEmpty();

    [Fact]
    public void The_example_is_the_docs_example()
    {
        var plan = PlanSettings.Example();

        plan.Years.ShouldBe(40);
        plan.StartingCash.ShouldBe(10_000m);
        (plan.Inflation.Minimum, plan.Inflation.Maximum).ShouldBe((0.01m, 0.04m));
        plan.Taxed.ShouldBeTrue();
        plan.You.Incomes.Single().Amount.ShouldBe(65_000m);
        plan.NetIncomeFromTaxation.ShouldBeTrue();
        (plan.Rent!.Name, plan.Rent.MonthlyAmount).ShouldBe(("Huur", 1_300m));
        (plan.LivingCosts!.Name, plan.LivingCosts.MonthlyAmount).ShouldBe(("Levensonderhoud", 1_500m));

        plan.Accounts.Select(account => account.Id).ShouldBe(["savings", "investments", "car-loan", "pension"]);
        plan.Savings().Name.ShouldBe("Spaarrekening");
        (plan.Savings().Return.Minimum, plan.Savings().Return.Maximum, plan.Savings().AssetClass).ShouldBe((0.01m, 0.03m, AssetClass.Savings));
        plan.Investments().Name.ShouldBe("Beleggingen");
        (plan.Investments().Return.Minimum, plan.Investments().Return.Maximum, plan.Investments().AssetClass).ShouldBe((-0.02m, 0.10m, AssetClass.Investments));
        (plan.CarLoan().Name, plan.CarLoan().Principal, plan.CarLoan().InterestRate.Maximum, plan.CarLoan().TermInMonths).ShouldBe(("Autolening", 15_000m, 0.07m, 48));
        plan.CarLoan().RepaymentType.ShouldBe(LoanRepaymentType.Annuity);
        (plan.Pension().Name, plan.Pension().AccumulationYears, plan.Pension().PayoutYears).ShouldBe(("Lijfrente", 30, 20));
        (plan.Pension().Return.Minimum, plan.Pension().Return.Maximum).ShouldBe((0.02m, 0.08m));

        plan.Milestones.Select(milestone => milestone.Id).ShouldBe(["goal", "house"]);
        (plan.Goal().Name, plan.Goal().Amount).ShouldBe(("Spaardoel", 50_000m));
        plan.Goal().AccountIds.ShouldBe(["savings"]);
        var house = plan.House();
        (house.Name, house.DownPaymentShare, house.CostsShare).ShouldBe(("Huis gekocht", 0.05m, 0.04m));
        house.PaidFromIds.ShouldBe(["savings"]);
        (house.NotBefore.Kind, house.NotBefore.MilestoneId).ShouldBe((MomentKind.Milestone, "goal"));
        (house.Home.Name, house.Home.Value, house.Home.YearlyCostShare, house.Home.IsOwnHome).ShouldBe(("Huis", 350_000m, 0.01m, true));
        house.Home.Mortgages.Select(mortgage => mortgage.Name).ShouldBe(["Bank", "Familielening"]);
        (house.Home.Mortgages[0].Principal, house.Home.Mortgages[0].RepaymentType, house.Home.Mortgages[0].InterestRate)
            .ShouldBe((null, MortgageRepaymentType.Annuity, 0.04m));
        (house.Home.Mortgages[1].Principal, house.Home.Mortgages[1].RepaymentType, house.Home.Mortgages[1].InterestRate)
            .ShouldBe((30_000m, MortgageRepaymentType.Linear, 0.02m));

        plan.Rules.Count.ShouldBe(3);
        (plan.SaveIntoSavings().AccountId, plan.SaveIntoSavings().Until.MilestoneId).ShouldBe(("savings", "house"));
        (plan.MaxOut().PensionId, plan.MaxOut().YearlyAmount, plan.MaxOut().From.MilestoneId).ShouldBe(("pension", null, "house"));
        plan.MaxOut().PaidFromIds.ShouldBe(["investments"]);
        (plan.SaveIntoInvestments().AccountId, plan.SaveIntoInvestments().From.MilestoneId).ShouldBe(("investments", "house"));
        plan.Withdrawals.ShouldBe(["savings", "investments"]);
    }

    [Fact]
    public void Every_call_gives_a_new_example() => PlanSettings.Example().ShouldNotBeSameAs(PlanSettings.Example());

    [Fact]
    public void The_example_has_no_issues() => PlanSettings.Example().Check().ShouldBeEmpty();

    [Fact]
    public void A_plan_calculates_twelve_months_a_year() => new PlanSettings { Years = 40 }.PeriodsToCalculate().ShouldBe(480);

    [Fact]
    public void It_has_ranges_when_any_rate_is_a_range()
    {
        PlanSettings.Example().HasRanges().ShouldBeTrue();
        PlanSamples.Saver(ranged: false).HasRanges().ShouldBeFalse();

        var cashRange = PlanSamples.Saver(ranged: false);
        cashRange.Cash.InterestRate = Samples.Between(0m, 0.01m);
        cashRange.HasRanges().ShouldBeTrue();

        var followUpRange = PlanSamples.Saver(ranged: false);
        followUpRange.Homes = [new HomeSetting { Name = "Huis", Value = 300_000m, Mortgages = [new MortgageSetting { Name = "Bank", Principal = 200_000m, FixedRateMonths = 12, FollowUpRate = Samples.Between(0.03m, 0.06m) }] }];
        followUpRange.HasRanges().ShouldBeTrue();

        var debtRange = PlanSamples.Saver(ranged: false);
        debtRange.Accounts.Add(new DebtSetting { Id = "debt", Name = "Schuld", Owed = 1_000m, MonthlyRepayment = 50m, InterestRate = Samples.Between(0m, 0.05m) });
        debtRange.HasRanges().ShouldBeTrue();
    }

    [Fact]
    public void It_is_taxed_only_when_the_taxes_are_on()
    {
        new PlanSettings().IsTaxed().ShouldBeTrue();
        new PlanSettings { Taxed = false }.IsTaxed().ShouldBeFalse();
    }

    [Fact]
    public void An_empty_plan_and_the_example_survive_a_round_trip()
    {
        RoundTrips(new PlanSettings());
        var example = RoundTrips(PlanSettings.Example());

        example.House().Home.Mortgages[1].Principal.ShouldBe(30_000m);
        example.MaxOut().PaidFromIds.ShouldBe(["investments"]);
    }

    [Fact]
    public void A_plan_with_every_kind_of_item_survives_a_round_trip()
    {
        var plan = PlanSettings.Example();
        plan.Partner = new TaxpayerSetting { Incomes = [new IncomeSetting { Amount = 30_000m, UntilYear = 2050 }], StatePensionYear = 2055, PensionAccrual = 500m };
        plan.Accounts.Add(new DebtSetting { Id = "debt", Name = "Familieschuld", Owed = 5_000m, MonthlyRepayment = 100m });
        plan.Homes.Add(new HomeSetting { Name = "Vakantiehuis", Value = 150_000m, IsOwnHome = false, Mortgages = [new MortgageSetting { Name = "Tweede hypotheek", Principal = 90_000m, FollowUpRate = Samples.Between(0.03m, 0.05m), FixedRateMonths = 60 }] });
        plan.OtherExpenses.Add(new CashFlowSetting { Name = "Opvang", MonthlyAmount = 800m, From = PlanSamples.InMonth(2027, 3), Until = PlanSamples.InYear(2031) });
        plan.Incomes.Add(new CashFlowSetting { Name = "Bijbaan", MonthlyAmount = 500m, RealTarget = new RealTargetSetting { MonthlyAmount = 900m, Years = 5 } });

        var copy = RoundTrips(plan);

        copy.Accounts[4].ShouldBeOfType<DebtSetting>().Owed.ShouldBe(5_000m);
        copy.Homes.Single().Mortgages.Single().FollowUpRate.ShouldNotBeNull().Maximum.ShouldBe(0.05m);
        (copy.OtherExpenses.Single().From.Kind, copy.OtherExpenses.Single().From.Month).ShouldBe((MomentKind.Month, 3));
        copy.Incomes.Single().RealTarget.ShouldNotBeNull().Years.ShouldBe(5);
        copy.Partner.ShouldNotBeNull().StatePensionYear.ShouldBe(2055);
    }

    [Fact]
    public void Every_kind_is_written_by_name()
    {
        var plan = PlanSettings.Example();
        plan.Accounts.Add(new DebtSetting { Id = "debt", Name = "Schuld", Owed = 1m, MonthlyRepayment = 1m });

        var json = RunnerJson.Serialize(plan);

        foreach (var kind in new[] { "pot", "loan", "debt", "pension", "goal", "purchase", "save", "contribute" })
        {
            json.ShouldContain($"\"kind\":\"{kind}\"");
        }
    }

    private static PlanSettings RoundTrips(PlanSettings plan)
    {
        var json = RunnerJson.Serialize(plan);

        var copy = RunnerJson.Deserialize<PlanSettings>(json);

        copy.ShouldNotBeSameAs(plan);
        RunnerJson.Serialize(copy).ShouldBe(json);
        return copy;
    }
}
