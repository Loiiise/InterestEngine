namespace InterestEngine.Plan.Tests;

// Everything goes through cash at the start of the month. Amounts are in money of the first year and change at the start
// of every year after it; with inflation of exactly 1 % a month an amount that follows inflation rises by 1.01^12 then.
public class CashFlowTests
{
    [Fact]
    public void Income_and_spending_go_through_cash_at_the_start_of_the_month()
    {
        var options = new PlanOptions
        {
            Cash = Plans.CashAtOnePercent,
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Salaris", 3_000m)],
                Rent = Plans.Item("Huur", 1_000m),
                LivingCosts = Plans.Item("Levensonderhoud", 1_500m),
                OtherExpenses = [Plans.Item("Auto", 200m)],
            },
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Income.ShouldBe(new Amount(3_000m, 3_000m));
        result.Expenses.ShouldBe(new Amount(2_700m, 2_700m));
        result.Adjustment.ShouldBe(new Amount(300m, 300m));
        result.Cash.Interest.Nominal.ShouldBe(3m);
        result.ClosingBalance.Nominal.ShouldBe(303m);
    }

    [Fact]
    public void Incomes_and_other_expenses_add_up()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Salaris", 2_000m), Plans.Item("Huurtoeslag", 300m)],
                OtherExpenses = [Plans.Item("Auto", 200m), Plans.Item("Kinderopvang", 600m)],
            },
        };

        var result = new PlanCalculator(options).CalculateFinal(0m, 1);

        result.Income.Nominal.ShouldBe(2_300m);
        result.Expenses.Nominal.ShouldBe(800m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(1_500m);
    }

    [Fact]
    public void Spending_that_income_cannot_pay_comes_out_of_cash()
    {
        var options = new PlanOptions { CashFlow = Plans.LivingCosts(1_500m) };

        var results = new PlanCalculator(options).CalculatePeriods(2_000m, 2);

        results[0].Cash.ClosingBalance.Nominal.ShouldBe(500m);
        results[1].Cash.ClosingBalance.Nominal.ShouldBe(-1_000m);
    }

    [Fact]
    public void An_item_applies_from_its_first_month_until_the_month_before_its_end()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Bonus", 1_000m, from: Moment.Month(2), until: Moment.Month(4))],
            },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 5);

        results.Select(result => result.Income.Nominal).ShouldBe([0m, 1_000m, 1_000m, 0m, 0m]);
    }

    [Fact]
    public void A_year_starts_at_its_first_month()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { LivingCosts = Plans.Item("Levensonderhoud", 500m, from: Moment.Year(2)) },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 13);

        results[11].Expenses.Nominal.ShouldBe(0m);
        results[12].Expenses.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void Rent_is_paid_in_every_month_of_its_window()
    {
        var options = new PlanOptions { CashFlow = new CashFlow { Rent = Plans.Item("Huur", 1_000m, until: Moment.Year(2)) } };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 13);

        results[0].Expenses.Nominal.ShouldBe(1_000m);
        results[11].Expenses.Nominal.ShouldBe(1_000m);
        results[12].Expenses.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void An_item_that_starts_never_applies_in_no_month()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { Income = [Plans.Item("Erfenis", 1_000m, from: Moment.Never)] },
        };

        new PlanCalculator(options).CalculatePeriods(0m, 24).ShouldAllBe(result => result.Income.Nominal == 0m);
    }

    [Fact]
    public void An_item_whose_window_is_empty_applies_in_no_month()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Bonus", 1_000m, from: Moment.Month(5), until: Moment.Month(3))],
            },
        };

        new PlanCalculator(options).CalculatePeriods(0m, 12).ShouldAllBe(result => result.Income.Nominal == 0m);
    }

    [Fact]
    public void An_item_follows_inflation_unless_set()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = new CashFlow { Income = [new CashFlowItem { Name = "Salaris", MonthlyAmount = 1_000m }] },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 13);

        results[11].Income.Nominal.ShouldBe(1_000m);
        results[12].Income.Nominal.ShouldBe(1_126.825030131969720661201m);
    }

    [Fact]
    public void An_item_without_an_indexation_keeps_its_amount()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = Plans.Income(1_000m),
        };

        new PlanCalculator(options).CalculatePeriods(0m, 25).ShouldAllBe(result => result.Income.Nominal == 1_000m);
    }

    [Fact]
    public void An_annual_increase_compounds_every_year()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Salaris", 1_000m, new Indexation { AnnualIncrease = 0.05m })],
            },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 25);

        results[11].Income.Nominal.ShouldBe(1_000m);
        results[12].Income.Nominal.ShouldBe(1_050m);
        results[24].Income.Nominal.ShouldBe(1_102.5m);
    }

    [Fact]
    public void An_item_follows_its_linked_share_of_inflation()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = new CashFlow
            {
                LivingCosts = Plans.Item("Levensonderhoud", 1_000m, new Indexation { InflationLinkage = 0.5m }),
            },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 13);

        results[12].Expenses.Nominal.ShouldBe(1_063.4125150659848603306005m);
    }

    [Fact]
    public void An_item_that_starts_later_is_in_money_of_the_first_year()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = new CashFlow
            {
                Income = [new CashFlowItem { Name = "AOW", MonthlyAmount = 1_000m, From = Moment.Year(2) }],
            },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 13);

        results[11].Income.Nominal.ShouldBe(0m);
        results[12].Income.Nominal.ShouldBe(1_126.825030131969720661201m);
    }

    [Fact]
    public void Income_and_spending_are_deflated_at_the_start_of_the_month()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = new CashFlow { Income = [Plans.Item("Salaris", 1_000m)], LivingCosts = Plans.Item("Leven", 400m) },
        };

        var result = new PlanCalculator(options).CalculatePeriods(0m, 2)[1];

        result.Income.ShouldBe(new Amount(1_000m, 1_000m / 1.01m));
        result.Expenses.ShouldBe(new Amount(400m, 400m / 1.01m));
    }

    [Fact]
    public void A_real_target_is_reached_by_the_same_rise_every_year()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { Income = [Salary(1_000m, new RealTarget { MonthlyAmount = 1_210m, Years = 2 })] },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 37);

        results[11].Income.Nominal.ShouldBe(1_000m);
        results[12].Income.Nominal.ShouldBe(1_100m);
        results[24].Income.Nominal.ShouldBe(1_210m);
        results[36].Income.Nominal.ShouldBe(1_210m);
    }

    [Fact]
    public void A_real_target_in_one_year_is_reached_at_the_first_raise()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { Income = [Salary(1_000m, new RealTarget { MonthlyAmount = 1_234.5678m, Years = 1 })] },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 25);

        results[12].Income.Nominal.ShouldBe(1_234.5678m);
        results[24].Income.Nominal.ShouldBe(1_234.5678m);
    }

    [Fact]
    public void A_real_target_lands_exactly_on_its_amount()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { Income = [Salary(3_000m, new RealTarget { MonthlyAmount = 4_500m, Years = 10 })] },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 133);

        // About 4.1 % a year: 3,000 times 1.5 to the power 1/10.
        results[12].Income.Nominal.ShouldBeApproximately(3_124.1392319772317605385730307m);
        results[120].Income.Nominal.ShouldBe(4_500m);
        results[132].Income.Nominal.ShouldBe(4_500m);
    }

    [Fact]
    public void A_real_target_follows_inflation_in_full()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            CashFlow = new CashFlow { Income = [Salary(1_000m, new RealTarget { MonthlyAmount = 1_100m, Years = 1 })] },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 25);

        results[12].Income.Nominal.ShouldBe(1_239.5075331451666927273211m);
        results[24].Income.Nominal.ShouldBeApproximately(1_100m * DecimalMath.Pow(1.01m, 24));
    }

    [Fact]
    public void A_real_target_can_be_a_decline()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow { Income = [Salary(1_000m, new RealTarget { MonthlyAmount = 810m, Years = 2 })] },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 25);

        results[12].Income.Nominal.ShouldBe(900m);
        results[24].Income.Nominal.ShouldBe(810m);
    }

    [Fact]
    public void The_real_growth_starts_when_the_item_starts()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow
            {
                Income = [Salary(1_000m, new RealTarget { MonthlyAmount = 1_210m, Years = 2 }) with { From = Moment.Year(3) }],
            },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 61);

        results[23].Income.Nominal.ShouldBe(0m);
        results[24].Income.Nominal.ShouldBe(1_000m);
        results[36].Income.Nominal.ShouldBe(1_100m);
        results[48].Income.Nominal.ShouldBe(1_210m);
        results[60].Income.Nominal.ShouldBe(1_210m);
    }

    [Fact]
    public void An_item_that_starts_during_a_year_first_grows_at_the_start_of_the_next()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow
            {
                Income = [Salary(1_000m, new RealTarget { MonthlyAmount = 1_210m, Years = 2 }) with { From = Moment.Month(17) }],
            },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 37);

        results[15].Income.Nominal.ShouldBe(0m);
        results[16].Income.Nominal.ShouldBe(1_000m);
        results[23].Income.Nominal.ShouldBe(1_000m);
        results[24].Income.Nominal.ShouldBe(1_100m);
        results[36].Income.Nominal.ShouldBe(1_210m);
    }

    [Fact]
    public void Spending_can_have_a_real_target_too()
    {
        var options = new PlanOptions
        {
            CashFlow = new CashFlow
            {
                LivingCosts = new CashFlowItem
                {
                    Name = "Levensonderhoud",
                    MonthlyAmount = 1_500m,
                    RealTarget = new RealTarget { MonthlyAmount = 1_815m, Years = 2 },
                },
            },
        };

        var results = new PlanCalculator(options).CalculatePeriods(0m, 25);

        results[12].Expenses.Nominal.ShouldBe(1_650m);
        results[24].Expenses.Nominal.ShouldBe(1_815m);
    }

    private static CashFlowItem Salary(decimal monthlyAmount, RealTarget target) =>
        new() { Name = "Salaris", MonthlyAmount = monthlyAmount, RealTarget = target };
}
