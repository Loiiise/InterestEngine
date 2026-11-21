namespace InterestEngine.Plan.Tests;

// The milestones, and every moment at one, are checked when the calculator is created. Every test changes one thing in a
// plan with two goals, the second waiting for the first.
public class MilestoneValidationTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen");
    private static readonly PotAccount Investments = Plans.Pot("Beleggen");
    private static readonly Goal First = new() { Name = "Eerste", Accounts = [Savings], Amount = 1_000m };
    private static readonly Goal Second = new()
    {
        Name = "Tweede",
        Accounts = [Savings, Investments],
        Amount = 5_000m,
        NotBefore = Moment.At(First),
    };

    private static readonly Goal Elsewhere = new() { Name = "Elders", Accounts = [Savings], Amount = 1m };

    [Fact]
    public void Accepts_milestones() => Should.NotThrow(() => new PlanCalculator(Full()));

    [Fact]
    public void Rejects_null_milestones() => Reject<ArgumentException>(Full() with { Milestones = null! });

    [Fact]
    public void Rejects_a_null_milestone() => Reject<ArgumentException>(Full() with { Milestones = [First, null!] });

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Rejects_a_milestone_without_a_name(string? name) =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { Name = name! }] });

    [Fact]
    public void Rejects_two_milestones_with_the_same_name() =>
        Reject<ArgumentException>(Full() with { Milestones = [First, Second with { Name = First.Name }] });

    [Fact]
    public void Rejects_a_milestone_without_a_first_month() =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { NotBefore = null! }] });

    [Fact]
    public void Rejects_a_milestone_that_waits_for_a_later_one() =>
        Reject<ArgumentException>(Full() with { Milestones = [Second, First] });

    [Fact]
    public void Rejects_a_milestone_that_waits_for_itself()
    {
        var goal = new Goal { Name = "Zelf", Accounts = [Savings], Amount = 1m };

        Reject<ArgumentException>(Full() with { Milestones = [goal with { NotBefore = Moment.At(goal) }] });
    }

    [Fact]
    public void Rejects_a_milestone_that_waits_for_one_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { NotBefore = Moment.At(Elsewhere) }] });

    [Fact]
    public void Rejects_a_goal_without_pots() =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { Accounts = null! }] });

    [Fact]
    public void Rejects_a_goal_of_no_pots() =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { Accounts = [] }] });

    [Fact]
    public void Rejects_a_null_pot_of_a_goal() =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { Accounts = [Savings, null!] }] });

    [Fact]
    public void Rejects_a_goal_of_a_pot_that_is_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { Accounts = [Plans.Pot("Elders")] }] });

    [Fact]
    public void Rejects_a_goal_of_a_pot_twice() =>
        Reject<ArgumentException>(Full() with { Milestones = [First with { Accounts = [Savings, Savings] }] });

    [Fact]
    public void Rejects_a_negative_goal() =>
        Reject<ArgumentOutOfRangeException>(Full() with { Milestones = [First with { Amount = -1m }] });

    [Fact]
    public void Rejects_an_item_that_starts_at_a_milestone_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with
        {
            CashFlow = new CashFlow { Income = [Plans.Item("Bonus", 500m, from: Moment.At(Elsewhere))] },
        });

    [Fact]
    public void Rejects_an_item_that_stops_at_a_milestone_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with
        {
            CashFlow = new CashFlow { Rent = Plans.Item("Huur", 500m, until: Moment.At(Elsewhere)) },
        });

    [Fact]
    public void Rejects_a_rule_that_waits_for_a_milestone_not_in_the_plan() =>
        Reject<ArgumentException>(Full() with
        {
            Allocation = [new Save { Account = Savings, Until = Moment.At(Elsewhere) }],
        });

    [Fact]
    public void Accepts_windows_at_milestones_in_the_plan() =>
        Should.NotThrow(() => new PlanCalculator(Full() with
        {
            CashFlow = new CashFlow
            {
                Income = [Plans.Item("Bonus", 500m, from: Moment.At(First))],
                Rent = Plans.Item("Huur", 500m, until: Moment.At(Second)),
            },
            Allocation = [new Save { Account = Savings, Until = Moment.At(First) }, new Save { Account = Investments }],
        }));

    /// <summary>A plan with two goals, the second waiting for the first; it is valid.</summary>
    private static PlanOptions Full() =>
        new() { Accounts = [Savings, Investments], Milestones = [First, Second] };

    private static void Reject<TException>(PlanOptions options)
        where TException : Exception =>
        Should.Throw<TException>(() => new PlanCalculator(options));
}
