namespace InterestEngine.Plan.Tests;

// A pension returns 5 % a year, saves for two years and pays out in the third: a contribution of 1,200 at the start of
// each of the first two years grows to 1,260 and then 2,583, and the third year pays out everything, 2,712.15. Cash gets
// 100 a month and starts with 1,100, so it pays every contribution exactly.
public class PensionTests
{
    private static readonly PensionAccount Pension =
        Plans.Pension("Lijfrente", 0.05m, accumulationYears: 2, payoutYears: 1);

    [Fact]
    public void A_contribution_is_paid_from_cash_at_the_start_of_every_accumulation_year()
    {
        var results = Run(Options(), months: 36);

        results[0].Accounts[Pension].Deposits.ShouldBe(new Amount(1_200m, 1_200m));
        results[1].Accounts[Pension].Deposits.Nominal.ShouldBe(0m);
        results[12].Accounts[Pension].Deposits.Nominal.ShouldBe(1_200m);
        results[24].Accounts[Pension].Deposits.Nominal.ShouldBe(0m);
        results[0].Cash.ClosingBalance.Nominal.ShouldBe(0m);
        results[12].Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void The_pension_calculates_its_year_in_the_last_month_of_the_year()
    {
        var results = Run(Options(), months: 24);

        results.Take(11).ShouldAllBe(result => result.Of(Pension) == null);
        var year = results[11].Of(Pension).ShouldNotBeNull();
        year.PeriodNumber.ShouldBe(1);
        year.Contribution.Nominal.ShouldBe(1_200m);
        year.ClosingBalance.Nominal.ShouldBe(1_260m);
        results[23].Of(Pension).ShouldNotBeNull().ClosingBalance.Nominal.ShouldBe(2_583m);
    }

    [Fact]
    public void Between_year_ends_the_plan_values_the_pension_at_what_it_grew_to()
    {
        var monthly = Plans.Monthly(0.05m);

        var results = Run(Options(), months: 13);

        results[0].Accounts[Pension].ClosingBalance.Nominal.ShouldBeApproximately(1_200m * (1m + monthly));
        results[5].Accounts[Pension].ClosingBalance.Nominal
            .ShouldBeApproximately(1_200m * DecimalMath.Pow(1m + monthly, 6));
        results[11].Accounts[Pension].ClosingBalance.Nominal.ShouldBe(1_260m);
        results[12].Accounts[Pension].OpeningBalance.Nominal.ShouldBe(1_260m);
        results[12].Accounts[Pension].ClosingBalance.Nominal.ShouldBeApproximately(2_460m * (1m + monthly));
    }

    [Fact]
    public void The_returns_of_the_months_add_up_to_the_return_of_the_year()
    {
        var results = Run(Options(), months: 12);

        results.Sum(result => result.Accounts[Pension].Interest.Nominal).ShouldBeApproximately(60m);
    }

    [Fact]
    public void The_payout_comes_into_cash_at_the_end_of_the_year()
    {
        var result = Run(Options(), months: 36)[35];

        result.Accounts[Pension].Withdrawals.ShouldBe(new Amount(2_712.15m, 2_712.15m));
        result.Accounts[Pension].ClosingBalance.Nominal.ShouldBe(0m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(5_012.15m);
    }

    [Fact]
    public void The_pension_runs_as_the_pension_calculator_runs_it()
    {
        var options = Options() with { AnnualInflationRate = Rate.Fixed(0.02m) };

        var results = Run(options, months: 36);

        new[] { results[11], results[23], results[35] }.Select(result => result.Of(Pension)!)
            .ShouldBe(new PensionCalculator(Pension.Options with
                {
                    Contribution = 1_200m,
                    AnnualInflationRate = Rate.Fixed(0.02m),
                })
                .CalculatePeriods(0m, 3));
    }

    [Fact]
    public void A_pension_counts_towards_net_worth()
    {
        var results = Run(Options(), months: 12);

        results[0].ClosingBalance.Nominal.ShouldBeApproximately(1_200m * (1m + Plans.Monthly(0.05m)));
        results[11].ClosingBalance.Nominal.ShouldBe(2_360m);
    }

    [Fact]
    public void A_pension_starts_with_its_starting_balance()
    {
        var pension = Plans.Pension("Lijfrente", 0.05m, accumulationYears: 2, payoutYears: 1, startingBalance: 10_000m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(100m),
            Accounts = [pension],
            Allocation = [Contribution(pension, 1_200m)],
        };

        var results = new PlanCalculator(options).CalculatePeriods(1_100m, 12);

        results[0].OpeningBalance.Nominal.ShouldBe(11_100m);
        results[11].Of(pension).ShouldNotBeNull().ClosingBalance.Nominal.ShouldBe(11_760m);
    }

    [Fact]
    public void A_contribution_is_made_only_in_the_first_month_of_a_year_in_its_window()
    {
        var results = Run(Options(Contribution(Pension, 1_200m) with { From = Moment.Month(5) }), months: 13);

        results[0].Accounts[Pension].Deposits.Nominal.ShouldBe(0m);
        results[4].Accounts[Pension].Deposits.Nominal.ShouldBe(0m);
        results[12].Accounts[Pension].Deposits.Nominal.ShouldBe(1_200m);
    }

    [Fact]
    public void The_pots_a_contribution_is_paid_from_give_what_cash_cannot()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 2_000m);
        var options = new PlanOptions
        {
            Accounts = [Pension, savings],
            Allocation = [Contribution(Pension, 1_200m) with { PaidFrom = [savings] }],
        };

        var result = new PlanCalculator(options).CalculateFinal(300m, 1);

        result.Accounts[savings].Withdrawals.Nominal.ShouldBe(900m);
        result.Accounts[Pension].Deposits.Nominal.ShouldBe(1_200m);
        result.Cash.ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_contribution_takes_only_what_cash_holds_above_its_reserve()
    {
        var options = new PlanOptions
        {
            Cash = new CashOptions { Reserve = 1_000m, ReserveIndexation = Indexation.None },
            Accounts = [Pension],
            Allocation = [Contribution(Pension, 1_200m)],
        };

        new PlanCalculator(options).CalculateFinal(1_500m, 1).Accounts[Pension].Deposits.Nominal.ShouldBe(500m);
    }

    [Fact]
    public void The_yearly_amount_follows_inflation_unless_set()
    {
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Accounts = [Pension],
            Allocation = [new ContributeToPension { Account = Pension, YearlyAmount = 1_000m }],
        };

        var results = new PlanCalculator(options).CalculatePeriods(5_000m, 13);

        results[0].Accounts[Pension].Deposits.Nominal.ShouldBe(1_000m);
        results[12].Accounts[Pension].Deposits.Nominal.ShouldBe(1_126.825030131969720661201m);
    }

    [Fact]
    public void The_contributions_of_every_rule_for_a_pension_add_up()
    {
        var results = Run(Options(Contribution(Pension, 1_000m), Contribution(Pension, 200m)), months: 12);

        results[0].Accounts[Pension].Deposits.Nominal.ShouldBe(1_200m);
        results[11].Of(Pension).ShouldNotBeNull().Contribution.Nominal.ShouldBe(1_200m);
    }

    [Fact]
    public void A_pension_shares_the_inflation_of_the_plan() =>
        Run(Options() with { AnnualInflationRate = Plans.InflationOfOnePercent }, months: 12)[11]
            .Of(Pension).ShouldNotBeNull().InflationRate.ShouldBe(Plans.OnePercentAMonth);

    [Fact]
    public void The_return_of_a_pension_is_placed_at_the_position_of_every_scenario()
    {
        var pension = Pension with
        {
            Options = Pension.Options with { AnnualInterestRate = Rate.Range(0.02m, 0.10m) },
            StartingBalance = 1_000m,
        };

        var result = Plans.Scenarios(new PlanOptions { Accounts = [pension] }).CalculateFinal(0m, 12);

        result.Minimum.Of(pension).ShouldNotBeNull().InterestRate.ShouldBe(0.02m);
        result.Maximum.Of(pension).ShouldNotBeNull().InterestRate.ShouldBe(0.10m);
        result.Average.Of(pension).ShouldNotBeNull().InterestRate.ShouldBe(0.06m);
        result.Random.Of(pension).ShouldNotBeNull().InterestRate.ShouldBe(0.04m);
    }

    [Fact]
    public void In_a_random_run_the_year_of_a_pension_compounds_the_returns_and_the_inflation_of_its_months()
    {
        var range = Rate.Range(0.02m, 0.10m);
        var pension = Pension with { Options = Pension.Options with { AnnualInterestRate = range }, StartingBalance = 1_000m };
        var mirror = Plans.Pot("Spiegel", range, 1_000m);
        var calculator = new ScenarioPlanCalculator(
            new PlanOptions { AnnualInflationRate = Rate.Range(0.01m, 0.03m), Accounts = [pension, mirror] },
            new SystemRandomSource(7),
            new RandomScenarioOptions { Runs = 3 });

        var results = calculator.CalculatePeriods(0m, 12);

        for (var run = 0; run < 3; run++)
        {
            var year = results[11].RandomRuns[run].Of(pension).ShouldNotBeNull();
            var growth = results.Aggregate(
                1m,
                (product, result) => product * (1m + result.RandomRuns[run].Of(mirror)!.InterestRate));

            (1m + year.InterestRate).ShouldBeApproximately(growth);
            (1m + year.InflationRate).ShouldBeApproximately(results[11].RandomRuns[run].PriceIndex);
        }
    }

    private static ContributeToPension Contribution(PensionAccount pension, decimal yearlyAmount) =>
        new() { Account = pension, YearlyAmount = yearlyAmount, AmountIndexation = Indexation.None };

    /// <summary>A plan with an income of 100 a month that contributes 1,200 a year to the pension, unless rules are given.</summary>
    private static PlanOptions Options(params AllocationRule[] rules) =>
        new()
        {
            CashFlow = Plans.Income(100m),
            Accounts = [Pension],
            Allocation = rules.Length > 0 ? rules : [Contribution(Pension, 1_200m)],
        };

    private static IReadOnlyList<PlanPeriodResult> Run(PlanOptions options, int months) =>
        new PlanCalculator(options).CalculatePeriods(1_100m, months);
}
