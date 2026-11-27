using InterestEngine.CompoundInterest;
using InterestEngine.Loan;
using InterestEngine.Mortgage;
using InterestEngine.Pension;
using InterestEngine.Plan;

namespace InterestEngine.Runner.Tests;

// How plan settings become the plan engine's options: every kind of item, the references and the moments.
public class PlanMappingTests
{
    [Fact]
    public void A_pot_becomes_a_monthly_pot_account()
    {
        var mapping = new PlanSettings
        {
            Taxed = false,
            Accounts = [new PotSetting { Id = "pot", Name = "Pot", StartingBalance = 500m, Return = Samples.Between(0.01m, 0.05m), AssetClass = AssetClass.Savings }],
        }.Map();

        var pot = mapping.Accounts["pot"].ShouldBeOfType<PotAccount>();
        pot.Name.ShouldBe("Pot");
        pot.StartingBalance.ShouldBe(500m);
        pot.Options.ShouldBe(new CompoundInterestOptions
        {
            Period = Period.Month,
            AnnualInterestRate = Rate.Range(0.01m, 0.05m),
            AssetClass = AssetClass.Savings,
        });
        mapping.Options.Accounts.ShouldBe([pot]);
    }

    [Fact]
    public void A_loan_becomes_a_loan_account_that_runs_from_the_start()
    {
        var loan = new PlanSettings
        {
            Accounts = [new LoanAccountSetting { Id = "loan", Name = "Autolening", Principal = 15_000m, InterestRate = Samples.Fixed(0.07m), TermInMonths = 48, RateConvention = AnnualRateConvention.Nominal }],
        }.Map().Accounts["loan"].ShouldBeOfType<LoanAccount>();

        loan.Name.ShouldBe("Autolening");
        loan.Principal.ShouldBe(15_000m);
        loan.Options.ShouldBe(new LoanOptions
        {
            Period = Period.Month,
            AnnualInterestRate = Rate.Fixed(0.07m),
            RepaymentType = LoanRepaymentType.Annuity,
            TermInPeriods = 48,
            InterestRateConvention = AnnualRateConvention.Nominal,
        });
    }

    [Fact]
    public void A_fixed_payment_loan_has_its_payment_and_no_term()
    {
        var loan = new PlanSettings
        {
            Accounts = [new LoanAccountSetting { Id = "loan", Name = "Krediet", Principal = 5_000m, RepaymentType = LoanRepaymentType.FixedPayment, Payment = 150m, TermInMonths = 48 }],
        }.Map().Accounts["loan"].ShouldBeOfType<LoanAccount>();

        loan.Options.Payment.ShouldBe(150m);
        loan.Options.TermInPeriods.ShouldBeNull();
    }

    [Fact]
    public void A_debt_becomes_a_pot_below_zero_with_a_repayment_before_the_choices()
    {
        var mapping = new PlanSettings
        {
            Accounts =
            [
                new PotSetting { Id = "savings", Name = "Spaarrekening" },
                new DebtSetting { Id = "debt", Name = "Familieschuld", Owed = 5_000m, InterestRate = Samples.Fixed(0.02m), MonthlyRepayment = 100m },
            ],
            Rules = [new SaveSetting { AccountId = "savings" }],
        }.Map();

        var debt = mapping.Accounts["debt"].ShouldBeOfType<PotAccount>();
        debt.StartingBalance.ShouldBe(-5_000m);
        debt.Options.ShouldBe(new CompoundInterestOptions { Period = Period.Month, AnnualInterestRate = Rate.Fixed(0.02m) });
        mapping.Options.Allocation.Count.ShouldBe(2);
        var repay = mapping.Options.Allocation[0].ShouldBeOfType<Repay>();
        repay.Account.ShouldBeSameAs(debt);
        repay.MonthlyAmount.ShouldBe(100m);
        repay.Indexation.ShouldBe(Indexation.None);
        mapping.Options.Allocation[1].ShouldBeOfType<Save>().Account.ShouldBeSameAs(mapping.Accounts["savings"]);
    }

    [Fact]
    public void A_pension_becomes_a_pension_account_without_contributions_of_its_own()
    {
        var pension = new PlanSettings
        {
            Partner = new TaxpayerSetting(),
            Accounts = [new PensionAccountSetting { Id = "pension", Name = "Lijfrente", StartingBalance = 4_000m, Return = Samples.Between(0.02m, 0.06m), AccumulationYears = 10, PayoutYears = 15, HeldByPartner = true }],
        }.Map().Accounts["pension"].ShouldBeOfType<PensionAccount>();

        pension.Name.ShouldBe("Lijfrente");
        pension.StartingBalance.ShouldBe(4_000m);
        pension.HeldByPartner.ShouldBeTrue();
        pension.Options.ShouldBe(new PensionOptions
        {
            AnnualInterestRate = Rate.Range(0.02m, 0.06m),
            AccumulationYears = 10,
            PayoutYears = 15,
        });
    }

    [Fact]
    public void A_home_owned_from_the_start_keeps_its_mortgages()
    {
        var home = new PlanSettings
        {
            Homes =
            [
                new HomeSetting
                {
                    Name = "Huis",
                    Value = 300_000m,
                    ValueGrowth = new GrowthSetting { Kind = GrowthKind.Custom, AnnualIncrease = 0.01m, InflationLinkage = 1m },
                    IsOwnHome = false,
                    YearlyCostShare = 0.01m,
                    Mortgages =
                    [
                        new MortgageSetting
                        {
                            Name = "Bank",
                            Principal = 200_000m,
                            RepaymentType = MortgageRepaymentType.Linear,
                            InterestRate = 0.035m,
                            TermYears = 20,
                            FixedRateMonths = 60,
                            FollowUpRate = Samples.Between(0.03m, 0.05m),
                            InterestDeductionMonths = 240,
                            AdditionalParts = [new MortgagePartSetting { Principal = 50_000m, RepaymentType = MortgageRepaymentType.InterestOnly, InterestRate = 0.04m }],
                            RateConvention = AnnualRateConvention.Effective,
                        },
                    ],
                },
            ],
        }.Map().Options.Homes.Single();

        (home.Name, home.Value, home.IsOwnHome, home.YearlyCostShare).ShouldBe(("Huis", 300_000m, false, 0.01m));
        home.ValueIndexation.ShouldBe(new Indexation { AnnualIncrease = 0.01m, InflationLinkage = 1m });
        var mortgage = home.Mortgages.Single();
        (mortgage.Name, mortgage.Principal).ShouldBe(("Bank", 200_000m));
        var options = mortgage.Options;
        options.RepaymentType.ShouldBe(MortgageRepaymentType.Linear);
        options.AnnualInterestRate.ShouldBe(0.035m);
        options.TermInMonths.ShouldBe(240);
        options.FixedRatePeriodInMonths.ShouldBe(60);
        options.FollowUpAnnualInterestRate.ShouldBe(Rate.Range(0.03m, 0.05m));
        options.InterestDeductionMonths.ShouldBe(240);
        options.InterestRateConvention.ShouldBe(AnnualRateConvention.Effective);
        options.AdditionalParts.ShouldBe([new MortgagePart { Principal = 50_000m, RepaymentType = MortgageRepaymentType.InterestOnly, AnnualInterestRate = 0.04m, TermInMonths = 360 }]);
        options.HomeValue.ShouldBe(0m);
        options.AnnualInflationRate.ShouldBeNull();
        options.Taxation.ShouldBeNull();
    }

    [Fact]
    public void The_example_maps_its_purchase_goal_rules_and_withdrawals_by_reference()
    {
        var mapping = PlanSettings.Example().Map();
        var options = mapping.Options;
        var savings = (PotAccount)mapping.Accounts["savings"];
        var investments = (PotAccount)mapping.Accounts["investments"];
        var pension = (PensionAccount)mapping.Accounts["pension"];

        options.Accounts.ShouldBe([savings, investments, mapping.Accounts["car-loan"], pension]);
        var goal = mapping.Milestones["goal"].ShouldBeOfType<Goal>();
        goal.Name.ShouldBe("Spaardoel");
        goal.Accounts.ShouldBe([savings]);
        goal.Amount.ShouldBe(50_000m);
        goal.AmountIndexation.ShouldBe(Indexation.Inflation);
        goal.NotBefore.ShouldBe(Moment.Start);

        var house = mapping.Milestones["house"].ShouldBeOfType<HomePurchase>();
        house.NotBefore.ShouldBe(Moment.At(goal));
        (house.DownPaymentShare, house.CostsShare).ShouldBe((0.05m, 0.04m));
        house.PaidFrom.ShouldBe([savings]);
        (house.Home.Name, house.Home.Value, house.Home.YearlyCostShare).ShouldBe(("Huis", 350_000m, 0.01m));
        house.Home.Mortgages.Select(mortgage => (mortgage.Name, mortgage.Principal)).ShouldBe([("Bank", (decimal?)null), ("Familielening", 30_000m)]);
        options.Milestones.ShouldBe([goal, house]);

        options.Allocation.Count.ShouldBe(3);
        var saveSavings = options.Allocation[0].ShouldBeOfType<Save>();
        saveSavings.Account.ShouldBeSameAs(savings);
        (saveSavings.From, saveSavings.Until).ShouldBe((Moment.Start, Moment.At(house)));
        var maxOut = options.Allocation[1].ShouldBeOfType<ContributeToPension>();
        maxOut.Account.ShouldBeSameAs(pension);
        maxOut.YearlyAmount.ShouldBeNull();
        maxOut.PaidFrom.ShouldBe([investments]);
        maxOut.From.ShouldBe(Moment.At(house));
        var saveInvestments = options.Allocation[2].ShouldBeOfType<Save>();
        saveInvestments.Account.ShouldBeSameAs(investments);
        saveInvestments.From.ShouldBe(Moment.At(house));
        options.Withdrawals.ShouldBe([savings, investments]);
    }

    [Fact]
    public void Every_kind_of_moment_becomes_the_engines_moment()
    {
        var mapping = new PlanSettings
        {
            StartYear = 2026,
            Accounts = [new PotSetting { Id = "savings", Name = "Spaarrekening" }],
            Milestones = [new GoalSetting { Id = "goal", Name = "Spaardoel", AccountIds = ["savings"], Amount = 1_000m }],
            OtherExpenses =
            [
                new CashFlowSetting { Name = "A", MonthlyAmount = 1m, From = PlanSamples.Start(), Until = PlanSamples.Never() },
                new CashFlowSetting { Name = "B", MonthlyAmount = 1m, From = PlanSamples.InMonth(2027, 3), Until = PlanSamples.InYear(2030) },
                new CashFlowSetting { Name = "C", MonthlyAmount = 1m, From = PlanSamples.At("goal"), Until = PlanSamples.InMonth(2026, 1) },
            ],
        }.Map();

        var items = mapping.Options.CashFlow.OtherExpenses;
        (items[0].From, items[0].Until).ShouldBe((Moment.Start, Moment.Never));
        (items[1].From, items[1].Until).ShouldBe((Moment.Month(15), Moment.Year(5)));
        (items[2].From, items[2].Until).ShouldBe((Moment.At(mapping.Milestones["goal"]), Moment.Month(1)));
    }

    [Fact]
    public void A_rule_takes_its_amounts_window_and_pots()
    {
        var mapping = new PlanSettings
        {
            Accounts =
            [
                new PotSetting { Id = "a", Name = "A" },
                new PotSetting { Id = "b", Name = "B" },
                new PensionAccountSetting { Id = "p", Name = "P" },
            ],
            Rules =
            [
                new SaveSetting { AccountId = "a", Share = 0.5m, MonthlyAmount = 200m, Target = 10_000m, AmountsGrowth = new GrowthSetting { Kind = GrowthKind.Stays }, PaidFromIds = ["b"], From = PlanSamples.InYear(2027) },
                new ContributeSetting { PensionId = "p", YearlyAmount = 3_000m, PaidFromIds = ["a"], Until = PlanSamples.InYear(2040) },
            ],
        }.Map();

        var save = mapping.Options.Allocation[0].ShouldBeOfType<Save>();
        save.Account.ShouldBeSameAs(mapping.Accounts["a"]);
        (save.Share, save.MonthlyAmount, save.Target, save.AmountsIndexation).ShouldBe((0.5m, 200m, 10_000m, Indexation.None));
        save.PaidFrom.ShouldBe([(PotAccount)mapping.Accounts["b"]]);
        (save.From, save.Until).ShouldBe((Moment.Year(2), Moment.Never));
        var contribution = mapping.Options.Allocation[1].ShouldBeOfType<ContributeToPension>();
        contribution.Account.ShouldBeSameAs(mapping.Accounts["p"]);
        (contribution.YearlyAmount, contribution.AmountIndexation).ShouldBe((3_000m, Indexation.Inflation));
        contribution.PaidFrom.ShouldBe([(PotAccount)mapping.Accounts["a"]]);
        (contribution.From, contribution.Until).ShouldBe((Moment.Start, Moment.Year(15)));
    }

    [Fact]
    public void Cash_and_the_cash_flow_land_in_their_options()
    {
        var options = new PlanSettings
        {
            Cash = new CashSetting { InterestRate = Samples.Fixed(0.001m), Reserve = 2_000m, ReserveGrowth = new GrowthSetting { Kind = GrowthKind.Stays }, AssetClass = AssetClass.Savings },
            NetIncomeFromTaxation = true,
            Incomes = [new CashFlowSetting { Name = "Bijbaan", MonthlyAmount = 500m, RealTarget = new RealTargetSetting { MonthlyAmount = 900m, Years = 5 } }],
            Rent = new CashFlowSetting { Name = "Huur", MonthlyAmount = 1_300m },
            LivingCosts = new CashFlowSetting { Name = "Levensonderhoud", MonthlyAmount = 1_500m, Growth = new GrowthSetting { Kind = GrowthKind.Custom, AnnualIncrease = 0.01m, InflationLinkage = 1m } },
            OtherExpenses = [new CashFlowSetting { Name = "Sport", MonthlyAmount = 50m }],
        }.ToOptions();

        options.Cash.ShouldBe(new CashOptions { AnnualInterestRate = Rate.Fixed(0.001m), Reserve = 2_000m, ReserveIndexation = Indexation.None, AssetClass = AssetClass.Savings });
        options.CashFlow.NetIncomeFromTaxation.ShouldBeTrue();
        options.CashFlow.Income.ShouldBe([new CashFlowItem { Name = "Bijbaan", MonthlyAmount = 500m, RealTarget = new RealTarget { MonthlyAmount = 900m, Years = 5 } }]);
        options.CashFlow.Rent.ShouldBe(new CashFlowItem { Name = "Huur", MonthlyAmount = 1_300m });
        options.CashFlow.LivingCosts.ShouldBe(new CashFlowItem { Name = "Levensonderhoud", MonthlyAmount = 1_500m, Indexation = new Indexation { AnnualIncrease = 0.01m, InflationLinkage = 1m } });
        options.CashFlow.OtherExpenses.ShouldBe([new CashFlowItem { Name = "Sport", MonthlyAmount = 50m }]);
    }

    [Fact]
    public void Without_rent_or_living_costs_there_are_none() =>
        new PlanSettings().ToOptions().CashFlow.Rent.ShouldBeNull();

    [Fact]
    public void A_taxed_plan_taxes_you_and_the_partner_under_one_system()
    {
        var options = new PlanSettings
        {
            StartYear = 2027,
            You = new TaxpayerSetting { Incomes = [new IncomeSetting { Amount = 70_000m, UntilYear = 2055 }], StatePensionYear = 2060, PensionAccrual = 1_000m },
            Partner = new TaxpayerSetting { Incomes = [new IncomeSetting { Amount = 30_000m }], StatePensionYear = 2058 },
        }.ToOptions();

        var taxation = options.Taxation.ShouldNotBeNull();
        taxation.System.ShouldBeSameAs(TaxSystemPresets.Newest(Country.Netherlands));
        taxation.StartYear.ShouldBe(2027);
        taxation.Income.ShouldBe([new Income { Amount = 70_000m, UntilYear = 2055 }]);
        (taxation.StatePensionYear, taxation.PensionAccrual).ShouldBe((2060, 1_000m));
        var partner = options.FiscalPartner.ShouldNotBeNull();
        partner.System.ShouldBeSameAs(TaxSystemPresets.Newest(Country.Netherlands));
        partner.StartYear.ShouldBe(2027);
        partner.Income.ShouldBe([new Income { Amount = 30_000m }]);
        (partner.StatePensionYear, partner.PensionAccrual).ShouldBe((2058, 0m));
    }

    [Fact]
    public void An_untaxed_plan_has_no_taxation_and_no_partner()
    {
        var options = new PlanSettings { Taxed = false, Partner = new TaxpayerSetting() }.ToOptions();

        options.Taxation.ShouldBeNull();
        options.FiscalPartner.ShouldBeNull();
    }

    [Fact]
    public void Inflation_and_the_currency_are_the_plans()
    {
        var options = new PlanSettings { Inflation = Samples.Between(0.01m, 0.04m) }.ToOptions();

        options.AnnualInflationRate.ShouldBe(Rate.Range(0.01m, 0.04m));
        options.Currency.ShouldBe(Currency.EUR);
    }

    [Fact]
    public void The_mapping_names_every_account_and_milestone_by_id()
    {
        var mapping = PlanSettings.Example().Map();

        mapping.Accounts.Keys.ShouldBe(["savings", "investments", "car-loan", "pension"], ignoreOrder: true);
        mapping.Milestones.Keys.ShouldBe(["goal", "house"], ignoreOrder: true);
        foreach (var account in mapping.Options.Accounts)
        {
            mapping.Accounts.Values.ShouldContain(account);
        }
    }

    [Fact]
    public void To_options_gives_the_options_of_the_mapping() =>
        PlanSettings.Example().ToOptions().Accounts.Select(account => account.Name)
            .ShouldBe(PlanSettings.Example().Map().Options.Accounts.Select(account => account.Name));
}
