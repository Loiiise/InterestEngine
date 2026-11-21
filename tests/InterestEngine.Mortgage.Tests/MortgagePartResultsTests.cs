using InterestEngine.Loan;

namespace InterestEngine.Mortgage.Tests;

public class MortgagePartResultsTests
{
    [Fact]
    public void Requires_parts() =>
        Should.Throw<ArgumentNullException>(() => new MortgagePartResults(null!));

    [Fact]
    public void Rejects_no_parts() =>
        Should.Throw<ArgumentException>(() => new MortgagePartResults([]));

    [Fact]
    public void Rejects_a_null_part() =>
        Should.Throw<ArgumentException>(() => new MortgagePartResults([Part(1_000m), null!]));

    [Fact]
    public void Holds_the_parts_in_their_order()
    {
        var main = Part(1_000m);
        var additional = Part(2_000m);

        var parts = new MortgagePartResults([main, additional]);

        parts.Count.ShouldBe(2);
        parts[0].ShouldBeSameAs(main);
        parts[1].ShouldBeSameAs(additional);
        parts.ToList().ShouldBe([main, additional]);
    }

    [Fact]
    public void Copies_the_parts()
    {
        List<LoanPeriodResult> source = [Part(1_000m)];
        var parts = new MortgagePartResults(source);

        source.Add(Part(2_000m));

        parts.Count.ShouldBe(1);
    }

    [Fact]
    public void Equal_parts_in_the_same_order_are_equal()
    {
        var first = new MortgagePartResults([Part(1_000m), Part(2_000m)]);
        var second = new MortgagePartResults([Part(1_000m), Part(2_000m)]);

        first.Equals(second).ShouldBeTrue();
        first.Equals((object)second).ShouldBeTrue();
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void Parts_in_another_order_are_not_equal() =>
        new MortgagePartResults([Part(1_000m), Part(2_000m)])
            .Equals(new MortgagePartResults([Part(2_000m), Part(1_000m)])).ShouldBeFalse();

    [Fact]
    public void Another_number_of_parts_is_not_equal() =>
        new MortgagePartResults([Part(1_000m)])
            .Equals(new MortgagePartResults([Part(1_000m), Part(2_000m)])).ShouldBeFalse();

    [Fact]
    public void Is_not_equal_to_null() =>
        new MortgagePartResults([Part(1_000m)]).Equals(null).ShouldBeFalse();

    [Fact]
    public void Mortgage_results_compare_their_parts_by_value()
    {
        var figures = TestResults.Create(1, 1_000m);

        var first = new MortgagePeriodResult(figures, new MortgagePartResults([Part(1_000m)]));
        var second = new MortgagePeriodResult(figures, new MortgagePartResults([Part(1_000m)]));

        first.ShouldBe(second);
    }

    private static LoanPeriodResult Part(decimal balance) =>
        new(TestResults.Create(1, balance)) { Payment = new Amount(balance / 100m, balance / 100m) };
}
