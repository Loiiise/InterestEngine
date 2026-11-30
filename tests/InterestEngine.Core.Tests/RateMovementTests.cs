namespace InterestEngine.Core.Tests;

public class RateMovementTests
{
    public static TheoryData<decimal> CorrelationsFromMinusOneToOne => [-1m, -0.5m, 0m, 0.5m, 1m];

    public static TheoryData<decimal> CorrelationsOutsideMinusOneToOne =>
        [-1.0001m, 1.0001m, -2m, 2m, decimal.MinValue, decimal.MaxValue];

    public static TheoryData<decimal> PersistencesFromZeroToOne => [0m, 0.5m, 1m];

    public static TheoryData<decimal> PersistencesOutsideZeroToOne =>
        [-0.0001m, 1.0001m, -1m, 2m, decimal.MinValue, decimal.MaxValue];

    [Fact]
    public void Independent_has_no_correlation_and_no_persistence()
    {
        RateMovement.Independent.Correlation.ShouldBe(0m);
        RateMovement.Independent.Persistence.ShouldBe(0m);
        RateMovement.Independent.ShouldBe(new RateMovement());
    }

    [Fact]
    public void The_default_has_a_correlation_of_0_2_and_a_persistence_of_0_6()
    {
        RateMovement.Default.Correlation.ShouldBe(0.2m);
        RateMovement.Default.Persistence.ShouldBe(0.6m);
    }

    [Fact]
    public void Random_scenario_options_default_to_the_default_movement() =>
        new RandomScenarioOptions().Movement.ShouldBe(RateMovement.Default);

    [Fact]
    public void Movements_with_the_same_settings_are_equal() =>
        new RateMovement { Correlation = 0.2m, Persistence = 0.6m }.ShouldBe(RateMovement.Default);

    [Theory]
    [MemberData(nameof(CorrelationsFromMinusOneToOne))]
    public void A_correlation_from_minus_1_to_1_is_accepted(decimal correlation) =>
        new RateMovement { Correlation = correlation }.Correlation.ShouldBe(correlation);

    [Theory]
    [MemberData(nameof(CorrelationsOutsideMinusOneToOne))]
    public void A_correlation_outside_minus_1_to_1_is_rejected(decimal correlation) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new RateMovement { Correlation = correlation });

    [Theory]
    [MemberData(nameof(PersistencesFromZeroToOne))]
    public void A_persistence_from_0_to_1_is_accepted(decimal persistence) =>
        new RateMovement { Persistence = persistence }.Persistence.ShouldBe(persistence);

    [Theory]
    [MemberData(nameof(PersistencesOutsideZeroToOne))]
    public void A_persistence_outside_0_to_1_is_rejected(decimal persistence) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new RateMovement { Persistence = persistence });

    [Fact]
    public void Changing_a_movement_with_with_is_checked_too() =>
        Should.Throw<ArgumentOutOfRangeException>(() => RateMovement.Default with { Correlation = 1.5m });
}
