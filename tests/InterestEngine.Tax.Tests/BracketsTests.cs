namespace InterestEngine.Tax.Tests;

// Every part of an amount is taxed at the rate of the bracket it falls in. Round thresholds and rates keep the values
// exact.
public class BracketsTests
{
    private static readonly Brackets TwoRates = [new(0m, 0.1m), new(1_000m, 0.2m)];

    // The amount and what 10 % up to 1,000 and 20 % above make of it.
    public static TheoryData<decimal, decimal> TwoRateAmounts => new()
    {
        { 0m, 0m },
        { 500m, 50m },
        { 1_000m, 100m },
        { 1_500m, 200m },
        { 10_000m, 1_900m },
    };

    public static TheoryData<decimal> AmountsBelow0 => [-0.01m, -1_000m, decimal.MinValue];

    // The 2026 box 1 brackets on an income, and the tax before credits.
    public static TheoryData<decimal, decimal> Box1Amounts => new()
    {
        { 38_883m, 13_900.6725m },
        { 39_400m, 14_094.8577m },
        { 50_000m, 18_076.2177m },
        { 100_000m, 39_432.1533m },
    };

    [Theory]
    [MemberData(nameof(TwoRateAmounts))]
    public void Every_part_of_an_amount_is_taxed_at_the_rate_of_its_bracket(decimal amount, decimal expected) =>
        TwoRates.Apply(amount).ShouldBe(expected);

    [Theory]
    [MemberData(nameof(AmountsBelow0))]
    public void An_amount_below_0_gives_0(decimal amount) => TwoRates.Apply(amount).ShouldBe(0m);

    [Theory]
    [MemberData(nameof(Box1Amounts))]
    public void The_2026_box_1_brackets_add_up(decimal income, decimal tax) => Dutch2026.Box1.Apply(income).ShouldBe(tax);

    [Fact]
    public void A_flat_rate_applies_to_the_whole_amount() => Brackets.Flat(0.36m).Apply(40_643m).ShouldBe(14_631.48m);

    [Fact]
    public void A_flat_rate_is_one_bracket_from_0() =>
        Brackets.Flat(0.36m).ToArray().ShouldBe([new Bracket(0m, 0.36m)]);

    [Fact]
    public void Empty_brackets_apply_nothing()
    {
        Brackets.Empty.Count.ShouldBe(0);
        Brackets.Empty.Apply(1_000m).ShouldBe(0m);
    }

    [Fact]
    public void The_index_raises_every_threshold() => TwoRates.Apply(1_500m, index: 2m).ShouldBe(150m);

    [Fact]
    public void The_index_leaves_the_rates_as_they_are() => TwoRates.Apply(3_000m, index: 2m).ShouldBe(400m);

    [Fact]
    public void Brackets_with_an_index_tax_an_indexed_amount_as_much_more() =>
        Dutch2026.Box1.Apply(55_000m, index: 1.1m).ShouldBeApproximately(1.1m * 18_076.2177m);

    [Fact]
    public void A_negative_rate_lowers_the_result() =>
        new Brackets([new(0m, 0m), new(1_000m, -0.1m)]).Apply(1_500m).ShouldBe(-50m);

    [Fact]
    public void A_collection_expression_creates_them()
    {
        Brackets brackets = [new(0m, 0.1m), new(1_000m, 0.2m)];

        brackets.Count.ShouldBe(2);
        brackets[0].ShouldBe(new Bracket(0m, 0.1m));
        brackets[1].ShouldBe(new Bracket(1_000m, 0.2m));
    }

    [Fact]
    public void They_keep_their_own_copy()
    {
        var source = new[] { new Bracket(0m, 0.1m) };
        var brackets = new Brackets(source);

        source[0] = new Bracket(0m, 0.5m);

        brackets[0].Rate.ShouldBe(0.1m);
    }

    [Fact]
    public void Equal_brackets_are_equal()
    {
        var copy = new Brackets([new(0m, 0.1m), new(1_000m, 0.2m)]);

        TwoRates.Equals(copy).ShouldBeTrue();
        TwoRates.GetHashCode().ShouldBe(copy.GetHashCode());
    }

    [Fact]
    public void Different_brackets_are_not_equal()
    {
        TwoRates.Equals(new Brackets([new(0m, 0.1m), new(1_000m, 0.3m)])).ShouldBeFalse();
        TwoRates.Equals(new Brackets([new(0m, 0.1m)])).ShouldBeFalse();
        TwoRates.Equals(null).ShouldBeFalse();
    }

    [Fact]
    public void Requires_brackets() => Should.Throw<ArgumentNullException>(() => new Brackets(null!));

    [Fact]
    public void The_first_bracket_must_start_at_0() =>
        Should.Throw<ArgumentException>(() => new Brackets([new(100m, 0.1m)]));

    [Fact]
    public void A_collection_expression_is_checked_too() =>
        Should.Throw<ArgumentException>(() =>
        {
            Brackets brackets = [new(100m, 0.1m)];
            return brackets;
        });

    [Fact]
    public void A_bracket_must_start_higher_than_the_one_before()
    {
        Should.Throw<ArgumentException>(() => new Brackets([new(0m, 0.1m), new(0m, 0.2m)]));
        Should.Throw<ArgumentException>(() => new Brackets([new(0m, 0.1m), new(1_000m, 0.2m), new(500m, 0.3m)]));
    }
}
