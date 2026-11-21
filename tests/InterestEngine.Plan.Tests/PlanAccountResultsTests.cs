namespace InterestEngine.Plan.Tests;

public class PlanAccountResultsTests
{
    private static readonly PotAccount Savings = Plans.Pot("Sparen");
    private static readonly PotAccount Investments = Plans.Pot("Beleggen");

    [Fact]
    public void Requires_results() => Should.Throw<ArgumentNullException>(() => new PlanAccountResults(null!));

    [Fact]
    public void A_plan_without_accounts_has_no_results() => new PlanAccountResults([]).Count.ShouldBe(0);

    [Fact]
    public void Rejects_a_null_result() =>
        Should.Throw<ArgumentException>(() => new PlanAccountResults([Result(Savings, 1_000m), null!]));

    [Fact]
    public void Rejects_two_results_of_the_same_account() =>
        Should.Throw<ArgumentException>(() =>
            new PlanAccountResults([Result(Savings, 1_000m), Result(Savings, 2_000m)]));

    [Fact]
    public void Holds_the_results_in_their_order()
    {
        var first = Result(Savings, 1_000m);
        var second = Result(Investments, 2_000m);

        var results = new PlanAccountResults([first, second]);

        results.Count.ShouldBe(2);
        results[0].ShouldBeSameAs(first);
        results[1].ShouldBeSameAs(second);
        results.ToList().ShouldBe([first, second]);
    }

    [Fact]
    public void Copies_the_results()
    {
        List<PlanAccountResult> source = [Result(Savings, 1_000m)];
        var results = new PlanAccountResults(source);

        source.Add(Result(Investments, 2_000m));

        results.Count.ShouldBe(1);
    }

    [Fact]
    public void Finds_the_result_of_an_account()
    {
        var second = Result(Investments, 2_000m);

        new PlanAccountResults([Result(Savings, 1_000m), second])[Investments].ShouldBeSameAs(second);
    }

    [Fact]
    public void Finds_the_result_of_an_equal_account()
    {
        var second = Result(Investments, 2_000m);

        new PlanAccountResults([Result(Savings, 1_000m), second])[Investments with { }].ShouldBeSameAs(second);
    }

    [Fact]
    public void Throws_for_an_account_without_a_result() =>
        Should.Throw<KeyNotFoundException>(() => new PlanAccountResults([Result(Savings, 1_000m)])[Investments]);

    [Fact]
    public void Requires_an_account_to_find() =>
        Should.Throw<ArgumentNullException>(() => new PlanAccountResults([Result(Savings, 1_000m)])[(PlanAccount)null!]);

    [Fact]
    public void Equal_results_in_the_same_order_are_equal()
    {
        var first = new PlanAccountResults([Result(Savings, 1_000m), Result(Investments, 2_000m)]);
        var second = new PlanAccountResults([Result(Savings, 1_000m), Result(Investments, 2_000m)]);

        first.Equals(second).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void Results_in_another_order_are_not_equal() =>
        new PlanAccountResults([Result(Savings, 1_000m), Result(Investments, 2_000m)])
            .Equals(new PlanAccountResults([Result(Investments, 2_000m), Result(Savings, 1_000m)])).ShouldBeFalse();

    [Fact]
    public void Another_number_of_results_is_not_equal() =>
        new PlanAccountResults([Result(Savings, 1_000m)])
            .Equals(new PlanAccountResults([Result(Savings, 1_000m), Result(Investments, 2_000m)])).ShouldBeFalse();

    [Fact]
    public void Is_not_equal_to_null() => new PlanAccountResults([Result(Savings, 1_000m)]).Equals(null).ShouldBeFalse();

    [Fact]
    public void Plan_results_compare_their_accounts_by_value()
    {
        var figures = TestResults.Create(1, 1_000m);

        var first = new PlanPeriodResult(figures, Cash(), new PlanAccountResults([Result(Savings, 1_000m)]));
        var second = new PlanPeriodResult(figures, Cash(), new PlanAccountResults([Result(Savings, 1_000m)]));

        first.ShouldBe(second);
    }

    [Fact]
    public void Of_gives_the_result_of_the_engine_of_an_account()
    {
        var engine = new CompoundInterestPeriodResult(TestResults.Create(1, 1_000m));
        var accounts = new PlanAccountResults([Result(Savings, 1_000m) with { EngineResult = engine }]);

        new PlanPeriodResult(TestResults.Create(1, 1_000m), Cash(), accounts).Of(Savings).ShouldBeSameAs(engine);
    }

    [Fact]
    public void Of_gives_nothing_for_an_engine_that_did_not_run()
    {
        var accounts = new PlanAccountResults([Result(Savings, 1_000m)]);

        new PlanPeriodResult(TestResults.Create(1, 1_000m), Cash(), accounts).Of(Savings).ShouldBeNull();
    }

    [Fact]
    public void Of_throws_for_an_account_that_is_not_in_the_plan()
    {
        var result = new PlanPeriodResult(
            TestResults.Create(1, 1_000m),
            Cash(),
            new PlanAccountResults([Result(Savings, 1_000m)]));

        Should.Throw<KeyNotFoundException>(() => result.Of(Investments));
    }

    private static CompoundInterestPeriodResult Cash() => new(TestResults.Create(1, 0m));

    private static PlanAccountResult Result(PotAccount account, decimal balance) =>
        new()
        {
            Account = account,
            OpeningBalance = new Amount(balance, balance),
            Deposits = default,
            Withdrawals = default,
            Interest = default,
            ClosingBalance = new Amount(balance, balance),
        };
}
