namespace InterestEngine.Plan.Tests;

// The homes owned from the start count towards net worth from the first month, and so do their mortgages, with the debt
// they still owe. The mortgages charge a nominal rate: 6 % a year is 0.5 % a month.
public class HomeTests
{
    public static TheoryData<decimal> Inflations => [0m, 0.02m, Plans.OnePercentAMonth, 0.25m];

    [Fact]
    public void A_plan_has_no_homes_or_milestones_unless_set()
    {
        var options = new PlanOptions();

        options.Homes.ShouldBeEmpty();
        options.Milestones.ShouldBeEmpty();
    }

    [Fact]
    public void A_home_is_lived_in_follows_inflation_and_costs_nothing_unless_set()
    {
        var home = new Home { Name = "Huis", Value = 300_000m };

        home.IsOwnHome.ShouldBeTrue();
        home.ValueIndexation.ShouldBe(Indexation.Inflation);
        home.YearlyCostShare.ShouldBe(0m);
        home.Mortgages.ShouldBeEmpty();
    }

    [Fact]
    public void A_home_owned_from_the_start_counts_towards_net_worth()
    {
        var mortgage = Plans.Mortgage("Hypotheek", 200_000m);
        var options = new PlanOptions { CashFlow = Plans.Income(1_000m), Homes = [Plans.Home("Huis", 300_000m, mortgage)] };

        var result = new PlanCalculator(options).CalculateFinal(5_000m, 1);

        result.OpeningBalance.ShouldBe(new Amount(105_000m, 105_000m));
        result.HomeValue.ShouldBe(new Amount(300_000m, 300_000m));
        result.Interest.Nominal.ShouldBe(-1_000m);
        result.ClosingBalance.Nominal.ShouldBe(105_000m);
    }

    [Fact]
    public void Its_mortgages_start_in_the_first_month_with_the_debt_they_still_owe()
    {
        var mortgage = Plans.Mortgage("Hypotheek", 200_000m);
        var options = new PlanOptions { CashFlow = Plans.Income(1_000m), Homes = [Plans.Home("Huis", 300_000m, mortgage)] };

        var engine = new PlanCalculator(options).CalculateFinal(5_000m, 1).Of(mortgage).ShouldNotBeNull();

        engine.PeriodNumber.ShouldBe(1);
        engine.OpeningBalance.Nominal.ShouldBe(200_000m);
        engine.Payment.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void There_is_no_rent_while_an_own_home_is_owned()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { Rent = Plans.Item("Huur", 1_000m) },
            Homes = [Plans.Home("Huis", 300_000m)],
        };

        new PlanCalculator(options).CalculatePeriods(0m, 3).ShouldAllBe(result => result.Expenses.Nominal == 0m);
    }

    [Fact]
    public void A_home_the_household_does_not_live_in_leaves_the_rent()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { Rent = Plans.Item("Huur", 1_000m) },
            Homes = [Plans.Home("Vakantiehuis", 200_000m) with { IsOwnHome = false }],
        };

        new PlanCalculator(options).CalculatePeriods(0m, 3).ShouldAllBe(result => result.Expenses.Nominal == 1_000m);
    }

    [Fact]
    public void A_home_costs_its_yearly_cost_share_every_month()
    {
        var options = new PlanOptions { Homes = [Plans.Home("Huis", 120_000m) with { YearlyCostShare = 0.01m }] };

        var result = new PlanCalculator(options).CalculateFinal(1_000m, 1);

        result.Expenses.Nominal.ShouldBe(100m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(900m);
    }

    [Fact]
    public void The_value_of_a_home_follows_inflation_unless_set()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Homes = [new Home { Name = "Huis", Value = 100_000m, YearlyCostShare = 0.012m }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(100_000m, 13);

        results[11].HomeValue.Nominal.ShouldBe(100_000m);
        results[12].HomeValue.Nominal.ShouldBe(112_682.5030131969720661201m);
        results[12].HomeValue.Real.ShouldBe(112_682.5030131969720661201m / results[12].PriceIndex);
        results[12].Interest.Nominal.ShouldBe(12_682.5030131969720661201m);
        results[0].Expenses.Nominal.ShouldBe(100m);
        results[12].Expenses.Nominal.ShouldBe(112.6825030131969720661201m);
    }

    [Fact]
    public void The_value_of_a_home_follows_its_own_indexation()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Homes = [Plans.Home("Huis", 100_000m)],
        };

        new PlanCalculator(options).CalculatePeriods(0m, 13)[12].HomeValue.Nominal.ShouldBe(100_000m);
    }

    [Theory]
    [MemberData(nameof(Inflations))]
    public void The_value_of_a_home_can_grow_without_following_inflation(decimal inflation)
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Rate.Fixed(inflation),
            Homes = [Plans.Home("Huis", 100_000m) with { ValueIndexation = new Indexation { AnnualIncrease = 0.03m } }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 25);

        results[11].HomeValue.Nominal.ShouldBe(100_000m);
        results[12].HomeValue.Nominal.ShouldBe(103_000m);
        results[24].HomeValue.Nominal.ShouldBe(106_090m);
    }

    [Fact]
    public void The_value_of_a_home_can_follow_part_of_inflation()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Homes = [Plans.Home("Huis", 100_000m) with { ValueIndexation = new Indexation { InflationLinkage = 0.5m } }],
        };

        new PlanCalculator(options).CalculatePeriods(0m, 13)[12].HomeValue.Nominal
            .ShouldBeApproximately(100_000m * (1m + 0.5m * Plans.OnePercentAMonth));
    }

    [Fact]
    public void The_value_of_a_home_can_grow_faster_than_inflation()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Homes =
            [
                Plans.Home("Huis", 100_000m) with { ValueIndexation = new Indexation { AnnualIncrease = 0.03m, InflationLinkage = 1m } },
            ],
        };

        new PlanCalculator(options).CalculatePeriods(0m, 13)[12].HomeValue.Nominal
            .ShouldBeApproximately(103_000m * Plans.YearOfOnePercentAMonth);
    }

    [Fact]
    public void A_fall_in_the_value_of_a_home_is_a_negative_return()
    {
        var options = new PlanOptions
        {
            Homes = [Plans.Home("Huis", 100_000m) with { ValueIndexation = new Indexation { AnnualIncrease = -0.05m } }],
        };

        var result = new PlanCalculator(options).CalculatePeriods(0m, 13)[12];

        result.HomeValue.Nominal.ShouldBe(95_000m);
        result.Interest.Nominal.ShouldBe(-5_000m);
    }

    [Fact]
    public void A_home_is_valued_as_the_mortgage_calculator_values_its_home()
    {
        var indexation = new Indexation { AnnualIncrease = 0.02m, InflationLinkage = 0.5m };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Homes = [Plans.Home("Huis", 300_000m) with { ValueIndexation = indexation }],
        };
        var mortgage = Plans.Mortgage("Hypotheek").Options with
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            HomeValue = 300_000m,
            HomeValueIndexation = indexation,
        };

        var plan = new PlanCalculator(options).CalculatePeriods(0m, 37);
        var standalone = new MortgageCalculator(mortgage).CalculatePeriods(200_000m, 37);

        plan.Select(result => result.HomeValue).ShouldBe(standalone.Select(result => result.HomeValue));
    }

    [Fact]
    public void Several_homes_count_together_and_every_one_of_their_mortgages_pays()
    {
        var first = Plans.Mortgage("Bank", 100_000m);
        var second = Plans.Mortgage("Familie", 50_000m);
        var rental = Plans.Mortgage("Beleggingshypotheek", 80_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(2_000m),
            Homes =
            [
                Plans.Home("Huis", 300_000m, first, second),
                Plans.Home("Verhuurd appartement", 150_000m, rental) with { IsOwnHome = false },
            ],
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.HomeValue.Nominal.ShouldBe(450_000m);
        result.Accounts.Select(account => account.Deposits.Nominal).ShouldBe([500m, 250m, 400m]);
        result.Cash.ClosingBalance.Nominal.ShouldBe(850m);
        result.ClosingBalance.Nominal.ShouldBe(220_850m);
    }

    [Fact]
    public void The_mortgages_come_after_the_other_accounts_in_the_results()
    {
        var savings = Plans.Pot("Sparen");
        var first = Plans.Mortgage("Bank", 100_000m);
        var second = Plans.Mortgage("Familie", 50_000m);
        var options = new PlanOptions { Accounts = [savings], Homes = [Plans.Home("Huis", 300_000m, first, second)] };

        new PlanCalculator(options).CalculateFinal(10_000m, 1).Accounts.Select(account => account.Account)
            .ShouldBe([savings, first, second]);
    }
}
