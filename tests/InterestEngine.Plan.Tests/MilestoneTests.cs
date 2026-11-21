namespace InterestEngine.Plan.Tests;

// The milestones are checked at the start of every month, in order, on what the pots hold at the end of the month before.
// The savings earn 0 % and, unless a test says otherwise, take everything that comes in.
public class MilestoneTests
{
    [Fact]
    public void A_goal_is_reached_at_the_start_of_the_month_after_its_pots_hold_the_amount()
    {
        var savings = Plans.Pot("Sparen");
        var goal = Goal(savings, 2_500m);

        var results = Run(Saving(savings) with { Milestones = [goal] }, months: 5);

        results.Select(result => result.Milestones.Count).ShouldBe([0, 0, 0, 1, 0]);
        results[3].Milestones.ShouldBe([goal]);
    }

    [Fact]
    public void A_goal_counts_the_pots_it_names_together()
    {
        var savings = Plans.Pot("Sparen");
        var investments = Plans.Pot("Beleggen");
        var goal = new Goal { Name = "Spaardoel", Accounts = [savings, investments], Amount = 1_500m };
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(1_000m),
            Accounts = [savings, investments],
            Allocation = [new Save { Account = savings, Share = 0.5m }, new Save { Account = investments }],
            Milestones = [goal],
        };

        var results = Run(options, months: 3);

        results[1].Milestones.ShouldBeEmpty();
        results[2].Milestones.ShouldBe([goal]);
    }

    [Fact]
    public void A_goal_its_pots_meet_from_the_start_is_reached_in_the_first_month()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);
        var goal = Goal(savings, 1_000m);

        Run(new PlanOptions { Accounts = [savings], Milestones = [goal] }, months: 1)[0].Milestones.ShouldBe([goal]);
    }

    [Fact]
    public void A_milestone_is_reached_only_once()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 5_000m);
        var goal = Goal(savings, 1_000m);

        Run(new PlanOptions { Accounts = [savings], Milestones = [goal] }, months: 3)
            .Select(result => result.Milestones.Count).ShouldBe([1, 0, 0]);
    }

    [Fact]
    public void A_milestone_is_not_reached_before_its_first_month()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 5_000m);
        var goal = Goal(savings, 1_000m) with { NotBefore = Moment.Month(3) };

        Run(new PlanOptions { Accounts = [savings], Milestones = [goal] }, months: 4)
            .Select(result => result.Milestones.Count).ShouldBe([0, 0, 1, 0]);
    }

    [Fact]
    public void The_amount_of_a_goal_follows_inflation_unless_set()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_100m);
        var goal = new Goal { Name = "Spaardoel", Accounts = [savings], Amount = 1_000m, NotBefore = Moment.Year(2) };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Accounts = [savings],
            Milestones = [goal],
        };

        Run(options, months: 24).ShouldAllBe(result => result.Milestones.Count == 0);
    }

    [Fact]
    public void The_amount_of_a_goal_follows_its_own_indexation()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_100m);
        var goal = new Goal
        {
            Name = "Spaardoel",
            Accounts = [savings],
            Amount = 1_000m,
            AmountIndexation = Indexation.None,
            NotBefore = Moment.Year(2),
        };
        var options = new PlanOptions
        {
            AnnualInflationRate = Plans.InflationOfOnePercent,
            Accounts = [savings],
            Milestones = [goal],
        };

        Run(options, months: 13)[12].Milestones.ShouldBe([goal]);
    }

    [Fact]
    public void A_milestone_can_wait_for_an_earlier_one_and_be_reached_in_the_same_month()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 5_000m);
        var first = Goal(savings, 1_000m) with { Name = "Eerste", NotBefore = Moment.Month(2) };
        var second = Goal(savings, 500m) with { Name = "Tweede", NotBefore = Moment.At(first) };

        var results = Run(new PlanOptions { Accounts = [savings], Milestones = [first, second] }, months: 3);

        results[0].Milestones.ShouldBeEmpty();
        results[1].Milestones.ShouldBe([first, second]);
        results[2].Milestones.ShouldBeEmpty();
    }

    [Fact]
    public void A_window_can_start_when_a_milestone_is_reached()
    {
        var savings = Plans.Pot("Sparen");
        var goal = Goal(savings, 2_500m);
        var options = Saving(savings) with
        {
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Salaris", 1_000m), Plans.Item("Bonus", 500m, from: Moment.At(goal))],
            },
            Milestones = [goal],
        };

        Run(options, months: 5).Select(result => result.Income.Nominal)
            .ShouldBe([1_000m, 1_000m, 1_000m, 1_500m, 1_500m]);
    }

    [Fact]
    public void A_window_can_stop_when_a_milestone_is_reached()
    {
        var savings = Plans.Pot("Sparen");
        var goal = Goal(savings, 2_000m);
        var options = Saving(savings) with
        {
            CashFlow = Plans.Income(1_000m) with { Rent = Plans.Item("Huur", 300m, until: Moment.At(goal)) },
            Milestones = [goal],
        };

        Run(options, months: 5).Select(result => result.Expenses.Nominal).ShouldBe([300m, 300m, 300m, 0m, 0m]);
    }

    [Fact]
    public void A_window_that_starts_at_a_milestone_never_reached_never_applies()
    {
        var savings = Plans.Pot("Sparen");
        var goal = Goal(savings, 1_000_000m);
        var options = Saving(savings) with
        {
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Salaris", 1_000m), Plans.Item("Bonus", 500m, from: Moment.At(goal))],
            },
            Milestones = [goal],
        };

        Run(options, months: 12).ShouldAllBe(result => result.Income.Nominal == 1_000m);
    }

    [Fact]
    public void A_window_that_stops_at_a_milestone_never_reached_never_ends()
    {
        var savings = Plans.Pot("Sparen");
        var goal = Goal(savings, 1_000_000m);
        var options = Saving(savings) with
        {
            CashFlow = Plans.Income(1_000m) with { Rent = Plans.Item("Huur", 300m, until: Moment.At(goal)) },
            Milestones = [goal],
        };

        Run(options, months: 12).ShouldAllBe(result => result.Expenses.Nominal == 300m);
    }

    [Fact]
    public void A_rule_can_switch_when_a_milestone_is_reached()
    {
        var savings = Plans.Pot("Sparen");
        var investments = Plans.Pot("Beleggen");
        var goal = Goal(savings, 2_500m);
        var options = new PlanOptions
        {
            CashFlow = Plans.Income(1_000m),
            Accounts = [savings, investments],
            Allocation =
            [
                new Save { Account = savings, Until = Moment.At(goal) },
                new Save { Account = investments, From = Moment.At(goal) },
            ],
            Milestones = [goal],
        };

        var results = Run(options, months: 5);

        results.Select(result => result.Accounts[savings].Deposits.Nominal).ShouldBe([1_000m, 1_000m, 1_000m, 0m, 0m]);
        results.Select(result => result.Accounts[investments].Deposits.Nominal).ShouldBe([0m, 0m, 0m, 1_000m, 1_000m]);
    }

    [Fact]
    public void Every_scenario_reaches_its_milestones_on_its_own()
    {
        var savings = Plans.Pot("Sparen", Rate.Range(0m, 0.4m), 1_000m);
        var goal = Goal(savings, 1_100m);

        var results = Plans.Scenarios(new PlanOptions { Accounts = [savings], Milestones = [goal] }).CalculatePeriods(0m, 24);

        // 40 % a year passes 1,100 in the fourth month, 20 % in the seventh, and 0 % never does.
        Plans.MonthReached(results.Select(result => result.Maximum), goal).ShouldBe(5);
        Plans.MonthReached(results.Select(result => result.Average), goal).ShouldBe(8);
        Plans.MonthReached(results.Select(result => result.Minimum), goal).ShouldBeNull();
    }

    private static Goal Goal(PotAccount pot, decimal amount) => new() { Name = "Spaardoel", Accounts = [pot], Amount = amount };

    /// <summary>A plan whose income of 1,000 a month all goes into the savings.</summary>
    private static PlanOptions Saving(PotAccount savings) =>
        new() { CashFlow = Plans.Income(1_000m), Accounts = [savings], Allocation = [new Save { Account = savings }] };

    private static IReadOnlyList<PlanPeriodResult> Run(PlanOptions options, int months) =>
        new PlanCalculator(options).CalculatePeriods(0m, months);
}
