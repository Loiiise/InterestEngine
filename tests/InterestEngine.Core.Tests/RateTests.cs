namespace InterestEngine.Core.Tests;

public class RateTests
{
    public static TheoryData<decimal> ValidRates => [-0.99m, -0.5m, 0m, 0.0001m, 0.05m, 1m, 25m];

    public static TheoryData<decimal> RatesOfMinus100PercentOrLower => [-1m, -1.0001m, -2m, -100m];

    [Theory]
    [MemberData(nameof(ValidRates))]
    public void Fixed_has_the_same_minimum_and_maximum(decimal value)
    {
        var rate = Rate.Fixed(value);

        rate.Minimum.ShouldBe(value);
        rate.Maximum.ShouldBe(value);
        rate.IsRange.ShouldBeFalse();
    }

    [Fact]
    public void Range_keeps_its_bounds()
    {
        var rate = Rate.Range(0.01m, 0.04m);

        rate.Minimum.ShouldBe(0.01m);
        rate.Maximum.ShouldBe(0.04m);
        rate.IsRange.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(ValidRates))]
    public void Range_with_equal_bounds_is_a_fixed_rate(decimal value)
    {
        var rate = Rate.Range(value, value);

        rate.IsRange.ShouldBeFalse();
        rate.ShouldBe(Rate.Fixed(value));
    }

    [Fact]
    public void Default_is_a_fixed_rate_of_zero()
    {
        default(Rate).IsRange.ShouldBeFalse();
        default(Rate).ShouldBe(Rate.Fixed(0m));
    }

    [Theory]
    [MemberData(nameof(RatesOfMinus100PercentOrLower))]
    public void Fixed_rejects_minus_100_percent_or_lower(decimal value) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Rate.Fixed(value));

    [Theory]
    [MemberData(nameof(RatesOfMinus100PercentOrLower))]
    public void Range_rejects_a_minimum_of_minus_100_percent_or_lower(decimal minimum) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Rate.Range(minimum, 0.05m));

    [Fact]
    public void Range_rejects_a_maximum_below_the_minimum() =>
        Should.Throw<ArgumentException>(() => Rate.Range(0.05m, 0.04m));
}
