namespace InterestEngine.Core.Tests;

// An indexed amount is multiplied at the start of every year after the first by (1 + increase) × (1 + linkage × the
// inflation of the year before): the rule a contribution linked to inflation follows, as a value of its own. Round
// numbers keep the factors exact.
public class IndexationTests
{
    public static TheoryData<decimal> IncreasesOfMinus100PercentOrLower => [-1m, -1.5m, decimal.MinValue];

    public static TheoryData<decimal> IncreasesAboveMinus100Percent => [-0.9999m, -0.5m, 0m, 0.03m, 10m];

    public static TheoryData<decimal> LinkagesOutsideZeroToOne =>
        [-0.0001m, 1.0001m, -1m, 2m, decimal.MinValue, decimal.MaxValue];

    public static TheoryData<decimal> LinkagesFromZeroToOne => [0m, 0.5m, 1m];

    // The increase, the linkage, the inflation of the year before, and the factor.
    public static TheoryData<decimal, decimal, decimal, decimal> Factors => new()
    {
        { 0m, 0m, 0.1m, 1m },
        { 0m, 1m, 0.1m, 1.1m },
        { 0m, 0.5m, 0.1m, 1.05m },
        { 0.02m, 0m, 0.1m, 1.02m },
        { 0.1m, 1m, 0.1m, 1.21m },
        { 0m, 1m, -0.1m, 0.9m },
        { 0.02m, 0.5m, 0.04m, 1.0404m },
        { -0.05m, 1m, 0m, 0.95m },
    };

    [Fact]
    public void The_default_is_None() => default(Indexation).ShouldBe(Indexation.None);

    [Fact]
    public void None_neither_grows_nor_follows_inflation()
    {
        Indexation.None.AnnualIncrease.ShouldBe(0m);
        Indexation.None.InflationLinkage.ShouldBe(0m);
    }

    [Fact]
    public void Inflation_follows_inflation_in_full_and_nothing_more()
    {
        Indexation.Inflation.AnnualIncrease.ShouldBe(0m);
        Indexation.Inflation.InflationLinkage.ShouldBe(1m);
    }

    [Theory]
    [MemberData(nameof(Factors))]
    public void The_factor_multiplies_the_increase_by_the_linked_inflation(
        decimal increase,
        decimal linkage,
        decimal inflation,
        decimal factor) =>
        new Indexation { AnnualIncrease = increase, InflationLinkage = linkage }.Factor(inflation).ShouldBe(factor);

    [Fact]
    public void None_has_a_factor_of_1_whatever_the_inflation()
    {
        Indexation.None.Factor(0.25m).ShouldBe(1m);
        Indexation.None.Factor(-0.1m).ShouldBe(1m);
    }

    [Fact]
    public void Inflation_has_the_inflation_as_its_factor() => Indexation.Inflation.Factor(0.03m).ShouldBe(1.03m);

    [Fact]
    public void An_increase_on_top_of_inflation_is_growth_in_real_terms() =>
        (Indexation.Inflation with { AnnualIncrease = 0.01m }).Factor(0.02m).ShouldBe(1.0302m);

    [Theory]
    [MemberData(nameof(IncreasesAboveMinus100Percent))]
    public void An_increase_above_minus_100_percent_is_accepted(decimal increase) =>
        new Indexation { AnnualIncrease = increase }.AnnualIncrease.ShouldBe(increase);

    [Theory]
    [MemberData(nameof(IncreasesOfMinus100PercentOrLower))]
    public void An_increase_of_minus_100_percent_or_lower_is_rejected(decimal increase) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new Indexation { AnnualIncrease = increase });

    [Theory]
    [MemberData(nameof(LinkagesFromZeroToOne))]
    public void A_linkage_from_0_to_1_is_accepted(decimal linkage) =>
        new Indexation { InflationLinkage = linkage }.InflationLinkage.ShouldBe(linkage);

    [Theory]
    [MemberData(nameof(LinkagesOutsideZeroToOne))]
    public void A_linkage_outside_0_to_1_is_rejected(decimal linkage) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new Indexation { InflationLinkage = linkage });

    [Fact]
    public void With_checks_the_new_value_too() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Indexation.Inflation with { InflationLinkage = 1.5m });

    [Fact]
    public void Equal_settings_are_equal() =>
        (Indexation.None with { InflationLinkage = 1m }).ShouldBe(Indexation.Inflation);
}
