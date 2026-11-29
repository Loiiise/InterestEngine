namespace InterestEngine.Plan.Tests;

// With NetIncomeFromTaxation the own income of the taxation comes into cash every month, after the income tax on it alone:
// a twelfth of it a month. A flat 40 % on 60,000 leaves 36,000, 3,000 a month.
public class PlanNetIncomeTests
{
    [Fact]
    public void A_cash_flow_takes_no_net_income_from_the_taxation_unless_set() =>
        new CashFlow().NetIncomeFromTaxation.ShouldBeFalse();

    [Fact]
    public void Every_month_a_twelfth_of_the_own_income_after_its_income_tax_comes_in()
    {
        var results = Calculate(NetIncome(PlanTaxes.Flat(0.4m)), 0m, 12);

        results.ShouldAllBe(result => result.Income.Nominal == 3_000m);
        results[11].Cash.ClosingBalance.Nominal.ShouldBe(36_000m);
        results[11].Taxes.ShouldBe(default(Amount));
    }

    [Fact]
    public void The_net_income_adds_up_with_the_incomes_of_the_cash_flow()
    {
        var options = NetIncome(PlanTaxes.Flat(0.4m)) with
        {
            CashFlow = new CashFlow { NetIncomeFromTaxation = true, Income = [Plans.Item("Bijbaan", 500m)] },
        };

        Calculate(options, 0m, 1)[0].Income.Nominal.ShouldBe(3_500m);
    }

    [Fact]
    public void The_net_income_follows_the_incomes_that_apply_in_the_year()
    {
        var options = NetIncome(PlanTaxes.Flat(0.4m)) with
        {
            Taxation = PlanTaxes.Of(PlanTaxes.Flat(0.4m)) with { Income = [new Income { FromYear = 2027, Amount = 60_000m }] },
        };

        var results = Calculate(options, 0m, 13);

        results[0].Income.ShouldBe(default(Amount));
        results[12].Income.Nominal.ShouldBe(3_000m);
    }

    [Fact]
    public void The_net_income_is_after_the_credits_of_the_income_tax()
    {
        var system = new TaxSystem
        {
            IncomeTax = [PlanTaxes.FlatIncomeTax(0.4m) with { Credits = [new TaxCredit { Amount = 3_000m }] }],
        };

        Calculate(NetIncome(system), 0m, 1)[0].Income.Nominal.ShouldBe(3_250m);
    }

    // 60,000 less 40 % income tax and 10 % contributions leaves 30,000: 2,500 a month.
    [Fact]
    public void The_net_income_is_after_the_social_contributions_on_it()
    {
        var system = new TaxSystem
        {
            IncomeTax = [PlanTaxes.FlatIncomeTax(0.4m) with { Contributions = [new SocialContribution { Brackets = Brackets.Flat(0.1m) }] }],
        };

        Calculate(NetIncome(system), 0m, 1)[0].Income.Nominal.ShouldBe(2_500m);
    }

    [Fact]
    public void The_net_income_follows_the_indexation_of_the_income_and_of_the_tax_amounts()
    {
        var options = NetIncome(PlanTaxes.Flat(0.4m)) with { AnnualInflationRate = Plans.InflationOfOnePercent };

        Calculate(options, 0m, 13)[12].Income.Nominal.ShouldBeApproximately(3_000m * Plans.YearOfOnePercentAMonth);
    }

    [Fact]
    public void What_the_plans_items_change_in_the_income_tax_comes_on_top()
    {
        var pension = Plans.Pension("Lijfrente", 0m, accumulationYears: 5, payoutYears: 5);
        var options = NetIncome(PlanTaxes.Flat(0.4m)) with
        {
            Accounts = [pension],
            Allocation = [PlanTaxes.Contribute(pension, 5_000m)],
        };

        var result = Calculate(options, 5_000m, 12)[11];

        // 5,000 to start with, twelve times 3,000 of net income, 5,000 contributed and 2,000 refunded.
        result.IncomeTaxOf().Settlement.Nominal.ShouldBe(-2_000m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(38_000m);
    }

    [Fact]
    public void Without_it_the_incomes_of_the_taxation_bring_nothing_into_cash()
    {
        var results = Calculate(new PlanOptions { Taxation = PlanTaxes.Of(PlanTaxes.Flat(0.4m), 60_000m) }, 0m, 12);

        results.ShouldAllBe(result => result.Income == default(Amount));
        results[11].Cash.ClosingBalance.ShouldBe(default(Amount));
    }

    /// <summary>A plan whose income is the net own income of a taxation from 2026.</summary>
    private static PlanOptions NetIncome(TaxSystem system, decimal income = 60_000m) => new()
    {
        Taxation = PlanTaxes.Of(system, income),
        CashFlow = new CashFlow { NetIncomeFromTaxation = true },
    };

    private static IReadOnlyList<PlanPeriodResult> Calculate(PlanOptions options, decimal startingAmount, int months) =>
        new PlanCalculator(options).CalculatePeriods(startingAmount, months);
}
