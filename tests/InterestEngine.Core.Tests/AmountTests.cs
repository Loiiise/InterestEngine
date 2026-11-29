namespace InterestEngine.Core.Tests;

// Amounts add up the way running totals do: nominal to nominal and real to real, each real value keeping the price
// index of the moment its money moved.
public class AmountTests
{
    [Fact]
    public void Adds_the_nominal_values_and_the_real_values() =>
        (new Amount(100m, 80m) + new Amount(50.5m, 40.25m)).ShouldBe(new Amount(150.5m, 120.25m));

    [Fact]
    public void Subtracts_the_nominal_values_and_the_real_values() =>
        (new Amount(100m, 80m) - new Amount(50.5m, 40.25m)).ShouldBe(new Amount(49.5m, 39.75m));

    [Fact]
    public void Adds_and_subtracts_amounts_below_zero()
    {
        (new Amount(-100m, -90m) + new Amount(30m, 25m)).ShouldBe(new Amount(-70m, -65m));
        (new Amount(30m, 25m) - new Amount(-100m, -90m)).ShouldBe(new Amount(130m, 115m));
    }

    [Fact]
    public void Nothing_added_or_subtracted_changes_nothing()
    {
        var amount = new Amount(1_234.5m, 987.25m);

        (amount + default(Amount)).ShouldBe(amount);
        (default(Amount) + amount).ShouldBe(amount);
        (amount - default(Amount)).ShouldBe(amount);
    }

    [Fact]
    public void An_amount_minus_itself_is_nothing()
    {
        var amount = new Amount(1_234.5m, 987.25m);

        (amount - amount).ShouldBe(default(Amount));
    }

    [Fact]
    public void Adding_is_the_same_in_either_order()
    {
        var first = new Amount(0.1m, 0.07m);
        var second = new Amount(2_000.25m, 1_500.125m);

        (first + second).ShouldBe(second + first);
    }

    [Fact]
    public void Deflating_divides_the_real_value_by_the_price_index()
    {
        Amount.Deflate(110m, 1.1m).ShouldBe(new Amount(110m, 100m));
        Amount.Deflate(-50m, 1.25m).ShouldBe(new Amount(-50m, -40m));
    }

    [Fact]
    public void At_the_start_of_the_calculation_the_real_value_is_the_nominal_one() =>
        Amount.Deflate(1_234.5m, 1m).ShouldBe(new Amount(1_234.5m, 1_234.5m));
}
