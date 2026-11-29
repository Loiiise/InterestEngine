namespace InterestEngine.Tax.Tests;

// A deduction that follows from the own income: an amount plus brackets on the income, from 0 up to the income itself.
public class IncomeDeductionTests
{
    /// <summary>10 % of the income, at most 14,000, as the French deduction for the costs of work.</summary>
    private static readonly IncomeDeduction TenPercentUpTo14000 = new() { Brackets = [new(0m, 0.1m), new(140_000m, 0m)] };

    /// <summary>1,000, less 10 % of the income above 10,000.</summary>
    private static readonly IncomeDeduction PhasingOut = new() { Amount = 1_000m, Brackets = [new(0m, 0m), new(10_000m, -0.1m)] };

    [Fact]
    public void A_new_deduction_deducts_nothing() => new IncomeDeduction().Calculate(50_000m).ShouldBe(0m);

    [Fact]
    public void A_fixed_amount_is_deducted_as_it_is() => new IncomeDeduction { Amount = 1_230m }.Calculate(50_000m).ShouldBe(1_230m);

    [Theory]
    [InlineData(50_000, 5_000)]
    [InlineData(140_000, 14_000)]
    [InlineData(200_000, 14_000)]
    public void A_share_of_the_income_stops_at_its_cap(decimal ownIncome, decimal deduction) =>
        TenPercentUpTo14000.Calculate(ownIncome).ShouldBe(deduction);

    [Fact]
    public void The_amount_and_the_brackets_add_up() =>
        new IncomeDeduction { Amount = 500m, Brackets = Brackets.Flat(0.1m) }.Calculate(10_000m).ShouldBe(1_500m);

    [Theory]
    [InlineData(1_000, 1_000)]
    [InlineData(0, 0)]
    [InlineData(-500, 0)]
    public void It_is_never_more_than_the_own_income(decimal ownIncome, decimal deduction) =>
        new IncomeDeduction { Amount = 1_230m }.Calculate(ownIncome).ShouldBe(deduction);

    [Theory]
    [InlineData(15_000, 500)]
    [InlineData(20_000, 0)]
    [InlineData(30_000, 0)]
    public void A_negative_rate_phases_it_out_but_never_below_0(decimal ownIncome, decimal deduction) =>
        PhasingOut.Calculate(ownIncome).ShouldBe(deduction);

    [Fact]
    public void The_amount_and_the_brackets_follow_the_index() =>
        PhasingOut.Calculate(15_000m, index: 1.1m).ShouldBe(700m);
}
