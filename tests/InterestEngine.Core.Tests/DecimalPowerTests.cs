namespace InterestEngine.Core.Tests;

// Powers and roots in decimal keep the precision of money: a root raised back to its degree gives the value again, to
// decimal's last digits.
public class DecimalPowerTests
{
    [Theory]
    [InlineData(2, 10, 1024)]
    [InlineData(1.05, 2, 1.1025)]
    [InlineData(-2, 3, -8)]
    [InlineData(7.5, 1, 7.5)]
    [InlineData(123.456, 0, 1)]
    public void Raises_a_value_to_a_whole_power(decimal value, int exponent, decimal expected) =>
        DecimalPower.Of(value, exponent).ShouldBe(expected);

    [Fact]
    public void A_negative_power_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => DecimalPower.Of(2m, -1)).ParamName.ShouldBe("exponent");

    [Theory]
    [InlineData(1024, 10, 2)]
    [InlineData(1.1025, 2, 1.05)]
    [InlineData(7.5, 1, 7.5)]
    [InlineData(1, 12, 1)]
    public void Takes_the_root_of_a_value(decimal value, int degree, decimal expected) =>
        DecimalPower.Root(value, degree).ShouldBe(expected);

    [Theory]
    [InlineData(1.05, 12)]
    [InlineData(0.5, 30)]
    [InlineData(3, 7)]
    public void A_root_raised_back_to_its_degree_gives_the_value(decimal value, int degree) =>
        DecimalPower.Of(DecimalPower.Root(value, degree), degree).ShouldBe(value, 0.000_000_000_000_000_000_001m);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void The_root_of_nothing_or_less_is_rejected(decimal value) =>
        Should.Throw<ArgumentOutOfRangeException>(() => DecimalPower.Root(value, 2)).ParamName.ShouldBe("value");

    [Fact]
    public void A_root_of_degree_below_one_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => DecimalPower.Root(2m, 0)).ParamName.ShouldBe("degree");
}
