namespace InterestEngine.Plan.Tests;

public class ReachedMilestonesTests
{
    private static readonly Goal First = new() { Name = "Eerste", Accounts = [], Amount = 1_000m };
    private static readonly Goal Second = new() { Name = "Tweede", Accounts = [], Amount = 2_000m };

    [Fact]
    public void Requires_milestones() => Should.Throw<ArgumentNullException>(() => new ReachedMilestones(null!));

    [Fact]
    public void Rejects_a_null_milestone() =>
        Should.Throw<ArgumentException>(() => new ReachedMilestones([First, null!]));

    [Fact]
    public void None_holds_no_milestones() => ReachedMilestones.None.Count.ShouldBe(0);

    [Fact]
    public void Holds_the_milestones_in_their_order()
    {
        var milestones = new ReachedMilestones([First, Second]);

        milestones.Count.ShouldBe(2);
        milestones[0].ShouldBeSameAs(First);
        milestones[1].ShouldBeSameAs(Second);
        milestones.ToList().ShouldBe([First, Second]);
    }

    [Fact]
    public void Copies_the_milestones()
    {
        List<Milestone> source = [First];
        var milestones = new ReachedMilestones(source);

        source.Add(Second);

        milestones.Count.ShouldBe(1);
    }

    [Fact]
    public void Equal_milestones_in_the_same_order_are_equal()
    {
        var first = new ReachedMilestones([First, Second]);
        var second = new ReachedMilestones([First, Second]);

        first.Equals(second).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void Milestones_in_another_order_are_not_equal() =>
        new ReachedMilestones([First, Second]).Equals(new ReachedMilestones([Second, First])).ShouldBeFalse();

    [Fact]
    public void Is_not_equal_to_null() => new ReachedMilestones([First]).Equals(null).ShouldBeFalse();

    [Fact]
    public void A_plan_result_has_no_milestones_and_no_homes_unless_set()
    {
        var result = new PlanPeriodResult(
            TestResults.Create(1, 1_000m),
            new CompoundInterestPeriodResult(TestResults.Create(1, 1_000m)),
            new PlanAccountResults([]));

        result.Milestones.ShouldBe(ReachedMilestones.None);
        result.HomeValue.ShouldBe(default(Amount));
    }

    [Fact]
    public void Plan_results_compare_their_milestones_by_value()
    {
        PlanPeriodResult Result() =>
            new(
                TestResults.Create(1, 1_000m),
                new CompoundInterestPeriodResult(TestResults.Create(1, 1_000m)),
                new PlanAccountResults([]))
            {
                Milestones = new ReachedMilestones([First]),
            };

        Result().ShouldBe(Result());
    }
}
