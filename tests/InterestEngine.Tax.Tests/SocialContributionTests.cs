namespace InterestEngine.Tax.Tests;

// A social contribution is a rate on the own income up to a ceiling: brackets that end at 0 %.
public class SocialContributionTests
{
    private static readonly SocialContribution UpToACeiling = new() { Brackets = [new(0m, 0.1m), new(50_000m, 0m)] };

    [Fact]
    public void Nothing_of_it_is_deductible_unless_set() =>
        new SocialContribution { Brackets = Brackets.Empty }.DeductibleShare.ShouldBe(0m);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(30_000, 3_000)]
    [InlineData(50_000, 5_000)]
    [InlineData(80_000, 5_000)]
    [InlineData(-1_000, 0)]
    public void It_is_its_rate_of_the_own_income_up_to_the_ceiling(decimal ownIncome, decimal contribution) =>
        UpToACeiling.Calculate(ownIncome).ShouldBe(contribution);

    [Fact]
    public void The_ceiling_follows_the_index() => UpToACeiling.Calculate(80_000m, index: 1.1m).ShouldBe(5_500m);

    [Fact]
    public void Its_rate_can_rise_in_steps() =>
        new SocialContribution { Brackets = [new(0m, 0.05m), new(10_000m, 0.1m)] }.Calculate(20_000m).ShouldBe(1_500m);
}
