namespace InterestEngine.Plan.Tests;

// A home of 100,000 is bought once the savings hold the own funds: a down payment of 10 % and costs of 5 %, 15,000. The
// savings earn 0 % and take what cash holds once the mortgage payment is set aside; with an income of 5,000 a month they
// hold 15,000 at the end of the third month, so the home is bought in the fourth. The bank's interest-only mortgage at 6 %
// a year borrows the rest, 90,000, and charges 450 a month.
public class HomePurchaseTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen");
    private static readonly MortgageAccount Bank = Plans.Mortgage("Bank");

    private static readonly HomePurchase Purchase = new()
    {
        Name = "Huis gekocht",
        Home = Plans.Home("Huis", 100_000m, Bank),
        DownPaymentShare = 0.1m,
        CostsShare = 0.05m,
        PaidFrom = [Savings],
    };

    [Fact]
    public void A_home_is_bought_once_its_pots_hold_the_own_funds()
    {
        var results = Run(Options(Purchase), months: 5);

        results.Select(result => result.Milestones.Count).ShouldBe([0, 0, 0, 1, 0]);
        results[3].Milestones.ShouldBe([Purchase]);
        results[2].HomeValue.Nominal.ShouldBe(0m);
        results[3].HomeValue.ShouldBe(new Amount(100_000m, 100_000m));
    }

    [Fact]
    public void The_own_funds_come_out_of_the_pots_at_the_start_of_the_month()
    {
        var account = Run(Options(Purchase), months: 4)[3].Accounts[Savings];

        account.OpeningBalance.Nominal.ShouldBe(15_000m);
        account.Withdrawals.Nominal.ShouldBe(15_000m);
        account.Deposits.Nominal.ShouldBe(4_550m);
        account.ClosingBalance.Nominal.ShouldBe(4_550m);
    }

    [Fact]
    public void The_mortgage_borrows_the_rest_of_the_price()
    {
        var results = Run(Options(Purchase), months: 4);

        results[2].Of(Bank).ShouldBeNull();
        var engine = results[3].Of(Bank).ShouldNotBeNull();
        engine.PeriodNumber.ShouldBe(1);
        engine.OpeningBalance.Nominal.ShouldBe(90_000m);
        engine.Payment.Nominal.ShouldBe(450m);

        var account = results[3].Accounts[Bank];
        account.OpeningBalance.Nominal.ShouldBe(0m);
        account.Withdrawals.Nominal.ShouldBe(90_000m);
        account.Deposits.Nominal.ShouldBe(450m);
        account.Interest.Nominal.ShouldBe(-450m);
        account.ClosingBalance.Nominal.ShouldBe(-90_000m);
    }

    [Fact]
    public void A_mortgage_before_its_home_is_bought_has_nothing()
    {
        var account = Run(Options(Purchase), months: 1)[0].Accounts[Bank];

        account.OpeningBalance.ShouldBe(default(Amount));
        account.Deposits.ShouldBe(default(Amount));
        account.Withdrawals.ShouldBe(default(Amount));
        account.Interest.ShouldBe(default(Amount));
        account.ClosingBalance.ShouldBe(default(Amount));
        account.EngineResult.ShouldBeNull();
    }

    [Fact]
    public void The_costs_of_buying_are_spent()
    {
        var result = Run(Options(Purchase), months: 4)[3];

        result.Expenses.Nominal.ShouldBe(5_000m);
        result.Adjustment.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void Buying_a_home_costs_net_worth_only_its_costs_and_the_interest()
    {
        var results = Run(Options(Purchase), months: 4);

        results[2].ClosingBalance.Nominal.ShouldBe(15_000m);
        results[3].ClosingBalance.Nominal.ShouldBe(14_550m);
    }

    [Fact]
    public void The_own_funds_come_from_the_pots_in_order()
    {
        var first = Plans.Pot("Eerste", startingBalance: 10_000m);
        var second = Plans.Pot("Tweede", startingBalance: 10_000m);
        var purchase = Purchase with { PaidFrom = [first, second] };

        var result = Run(new PlanOptions { Accounts = [first, second], Milestones = [purchase] }, months: 1)[0];

        result.Milestones.ShouldBe([purchase]);
        result.Accounts[first].Withdrawals.Nominal.ShouldBe(10_000m);
        result.Accounts[second].Withdrawals.Nominal.ShouldBe(5_000m);
    }

    [Fact]
    public void A_home_is_not_bought_before_the_first_month_of_its_purchase()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 20_000m);
        var purchase = Purchase with { PaidFrom = [savings], NotBefore = Moment.Month(3) };

        Run(new PlanOptions { Accounts = [savings], Milestones = [purchase] }, months: 3)
            .Select(result => result.Milestones.Count).ShouldBe([0, 0, 1]);
    }

    [Fact]
    public void The_price_follows_the_value_of_the_home()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 50_000m);
        var bank = Plans.Mortgage("Bank");
        var purchase = Purchase with
        {
            Home = new Home { Name = "Huis", Value = 100_000m, Mortgages = [bank] },
            PaidFrom = [savings],
            NotBefore = Moment.Year(2),
        };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Accounts = [savings],
            Milestones = [purchase],
        };

        var result = Run(options, months: 13)[12];

        result.Milestones.ShouldBe([purchase]);
        result.HomeValue.Nominal.ShouldBe(112_682.5030131969720661201m);
        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(16_902.375451979545809918015m);
        result.Of(bank).ShouldNotBeNull().OpeningBalance.Nominal.ShouldBe(101_414.25271187727485950809m);
    }

    [Fact]
    public void Every_mortgage_of_the_home_is_taken_out()
    {
        var bank = Plans.Mortgage("Bank");
        var family = Plans.Mortgage("Familie", 20_000m, annualInterestRate: 0.024m);
        var purchase = Purchase with { Home = Plans.Home("Huis", 100_000m, bank, family) };

        var result = Run(Options(purchase), months: 4)[3];

        result.Of(bank).ShouldNotBeNull().OpeningBalance.Nominal.ShouldBe(70_000m);
        result.Of(bank).ShouldNotBeNull().Payment.Nominal.ShouldBe(350m);
        result.Of(family).ShouldNotBeNull().OpeningBalance.Nominal.ShouldBe(20_000m);
        result.Of(family).ShouldNotBeNull().Payment.Nominal.ShouldBe(40m);
    }

    [Fact]
    public void A_fixed_principal_follows_the_value_of_the_home()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 50_000m);
        var bank = Plans.Mortgage("Bank");
        var family = Plans.Mortgage("Familie", 20_000m);
        var purchase = Purchase with
        {
            Home = new Home { Name = "Huis", Value = 100_000m, Mortgages = [bank, family] },
            PaidFrom = [savings],
            NotBefore = Moment.Year(2),
        };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Accounts = [savings],
            Milestones = [purchase],
        };

        var result = Run(options, months: 13)[12];

        result.Of(family).ShouldNotBeNull().OpeningBalance.Nominal.ShouldBe(22_536.50060263939441322402m);
        result.Of(bank).ShouldNotBeNull().OpeningBalance.Nominal.ShouldBe(78_877.75210923788044628407m);
    }

    [Fact]
    public void A_loan_part_follows_the_value_of_the_home()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 50_000m);
        var bank = WithPart(Plans.Mortgage("Bank"), 20_000m);
        var purchase = Purchase with
        {
            Home = new Home { Name = "Huis", Value = 100_000m, Mortgages = [bank] },
            PaidFrom = [savings],
            NotBefore = Moment.Year(2),
        };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Accounts = [savings],
            Milestones = [purchase],
        };

        var engine = Run(options, months: 13)[12].Of(bank).ShouldNotBeNull();

        // Like a fixed principal, the part is in money of the first year, so the rest of the price grows around it.
        engine.OpeningBalance.Nominal.ShouldBe(101_414.25271187727485950809m);
        engine.Parts[1].OpeningBalance.Nominal.ShouldBe(22_536.50060263939441322402m);
        engine.Parts[0].OpeningBalance.Nominal.ShouldBe(78_877.75210923788044628407m);
    }

    [Fact]
    public void A_home_whose_value_fell_is_bought_with_its_loan_parts_smaller()
    {
        // The value falls 5 % a year, so the home costs 95,000 in the second year. The part takes the whole rest of the
        // price in money of the first year, 90,000, which is 85,500 then: more than the rest would leave it unindexed.
        var savings = Plans.Pot("Sparen", startingBalance: 50_000m);
        var bank = WithPart(Plans.Mortgage("Bank"), 90_000m);
        var purchase = Purchase with
        {
            Home = new Home
            {
                Name = "Huis",
                Value = 100_000m,
                ValueIndexation = new Indexation { AnnualIncrease = -0.05m },
                Mortgages = [bank],
            },
            PaidFrom = [savings],
            NotBefore = Moment.Year(2),
        };

        var result = Run(new PlanOptions { Accounts = [savings], Milestones = [purchase] }, months: 13)[12];

        result.Milestones.ShouldBe([purchase]);
        var engine = result.Of(bank).ShouldNotBeNull();
        engine.OpeningBalance.Nominal.ShouldBe(85_500m);
        engine.Parts[1].OpeningBalance.Nominal.ShouldBe(85_500m);
        engine.Parts[0].OpeningBalance.Nominal.ShouldBe(0m);
        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(14_250m);
    }

    [Fact]
    public void A_home_can_be_bought_without_a_mortgage()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 200_000m);
        var purchase = new HomePurchase
        {
            Name = "Huis gekocht",
            Home = Plans.Home("Huis", 100_000m),
            DownPaymentShare = 1m,
            CostsShare = 0.05m,
            PaidFrom = [savings],
        };

        var result = Run(new PlanOptions { Accounts = [savings], Milestones = [purchase] }, months: 1)[0];

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(105_000m);
        result.HomeValue.Nominal.ShouldBe(100_000m);
        result.ClosingBalance.Nominal.ShouldBe(195_000m);
    }

    [Fact]
    public void Rent_stops_once_an_own_home_is_bought()
    {
        var options = Options(Purchase) with
        {
            CashFlow = Plans.Income(5_000m) with { Rent = Plans.Item("Huur", 1_000m) },
        };

        Run(options, months: 6).Select(result => result.Expenses.Nominal)
            .ShouldBe([1_000m, 1_000m, 1_000m, 1_000m, 5_000m, 0m]);
    }

    [Fact]
    public void Rent_goes_on_after_buying_a_home_that_is_not_lived_in()
    {
        var purchase = Purchase with { Home = Plans.Home("Huis", 100_000m, Bank) with { IsOwnHome = false } };
        var options = Options(purchase) with
        {
            CashFlow = Plans.Income(5_000m) with { Rent = Plans.Item("Huur", 1_000m) },
        };

        Run(options, months: 6).Select(result => result.Expenses.Nominal)
            .ShouldBe([1_000m, 1_000m, 1_000m, 1_000m, 6_000m, 1_000m]);
    }

    [Fact]
    public void A_home_that_is_bought_costs_its_running_costs_from_the_month_it_is_bought()
    {
        var purchase = Purchase with { Home = Plans.Home("Huis", 100_000m, Bank) with { YearlyCostShare = 0.012m } };

        Run(Options(purchase), months: 5).Select(result => result.Expenses.Nominal)
            .ShouldBe([0m, 0m, 0m, 5_100m, 100m]);
    }

    [Fact]
    public void A_window_can_start_when_the_home_is_bought()
    {
        var investments = Plans.Pot("Beleggen");
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(5_000m),
            Accounts = [Savings, investments],
            Allocation =
            [
                new Save { Account = Savings, Until = Moment.At(Purchase) },
                new Save { Account = investments, From = Moment.At(Purchase) },
            ],
            Milestones = [Purchase],
        };

        var result = Run(options, months: 4)[3];

        result.Accounts[Savings].Deposits.Nominal.ShouldBe(0m);
        result.Accounts[investments].Deposits.Nominal.ShouldBe(4_550m);
    }

    [Fact]
    public void A_mortgage_counts_its_months_from_the_purchase()
    {
        var bank = Plans.Mortgage("Bank", repaymentType: MortgageRepaymentType.Linear, termInMonths: 12);
        var purchase = Purchase with { Home = Plans.Home("Huis", 100_000m, bank) };

        var results = Run(Options(purchase), months: 16);

        results[3].Of(bank).ShouldNotBeNull().PeriodNumber.ShouldBe(1);
        results[13].Of(bank).ShouldNotBeNull().ClosingBalance.Nominal.ShouldBeGreaterThan(0m);
        results[14].Of(bank).ShouldNotBeNull().ClosingBalance.Nominal.ShouldBe(0m);
        results[14].Of(bank).ShouldNotBeNull().PeriodNumber.ShouldBe(12);
    }

    [Fact]
    public void Every_scenario_buys_the_home_once_it_can_pay_for_it()
    {
        var savings = Plans.Pot("Sparen", Rate.Range(0m, 0.4m), 14_000m);
        var purchase = Purchase with { PaidFrom = [savings] };

        var results = Plans.Scenarios(new PlanOptions { Accounts = [savings], Milestones = [purchase] })
            .CalculatePeriods(0m, 24);

        // 40 % a year takes 14,000 past 15,000 in the third month, 20 % in the fifth, and 0 % never does.
        Plans.MonthReached(results.Select(result => result.Maximum), purchase).ShouldBe(4);
        Plans.MonthReached(results.Select(result => result.Average), purchase).ShouldBe(6);
        Plans.MonthReached(results.Select(result => result.Minimum), purchase).ShouldBeNull();
    }

    /// <summary>A plan whose income goes into the savings, until the purchase and after it.</summary>
    private static PlanOptions Options(HomePurchase purchase) =>
        new()
        {
            CashFlow = Plans.Income(5_000m),
            Accounts = [Savings],
            Allocation = [new Save { Account = Savings }],
            Milestones = [purchase],
        };

    /// <summary>A mortgage with an interest-only loan part at 6 % a year besides its main part.</summary>
    private static MortgageAccount WithPart(MortgageAccount mortgage, decimal principal) =>
        mortgage with
        {
            Options = mortgage.Options with
            {
                AdditionalParts =
                [
                    new MortgagePart
                    {
                        Principal = principal,
                        RepaymentType = MortgageRepaymentType.InterestOnly,
                        AnnualInterestRate = 0.06m,
                    },
                ],
            },
        };

    private static IReadOnlyList<PlanPeriodResult> Run(PlanOptions options, int months) =>
        new PlanCalculator(options).CalculatePeriods(0m, months);
}
