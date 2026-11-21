namespace InterestEngine.Core.Tests;

// The oracle raises 1 + r to a negative power with DecimalMath, a different route from the engine's.
public class AnnuityTests
{
    public static TheoryData<decimal, decimal, int> Annuities => Grid.Of(
        [1_000m, 123_456.78m],
        [-0.05m, -0.001m, 0.001m, 0.01m, 0.1m],
        [1, 2, 12, 360]);

    public static TheoryData<decimal, int> Balances => Grid.Of([1_000m, 123_456.78m], [1, 3, 12, 360]);

    public static TheoryData<decimal, int> Schedules => Grid.Of([-0.01m, 0m, 0.001m, 0.01m], [1, 12, 60]);

    public static TheoryData<decimal> Rates => [-0.5m, -0.01m, 0m, 0.001m, 0.01m, 1m];

    public static TheoryData<int> FewerThanOnePeriod => [0, -1];

    public static TheoryData<decimal> RatesOfMinus100PercentOrLower => [-1m, -1.5m];

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Is_the_level_payment_of_the_closed_form(decimal balance, decimal rate, int periods) =>
        Annuity.Payment(balance, rate, periods).ShouldBeApproximately(Oracle.AnnuityPayment(balance, rate, periods));

    [Theory]
    [MemberData(nameof(Balances))]
    public void At_0_percent_is_the_balance_divided_by_the_periods(decimal balance, int periods) =>
        Annuity.Payment(balance, 0m, periods).ShouldBe(balance / periods);

    [Theory]
    [MemberData(nameof(Schedules))]
    public void Pays_off_the_balance_in_exactly_the_periods(decimal rate, int periods)
    {
        var payment = Annuity.Payment(10_000m, rate, periods);

        var debt = 10_000m;
        for (var period = 1; period <= periods; period++)
        {
            debt = debt * (1m + rate) - payment;
        }

        debt.ShouldBeApproximately(0m, 10_000m);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_single_period_pays_the_balance_with_its_interest(decimal rate) =>
        Annuity.Payment(1_000m, rate, 1).ShouldBeApproximately(1_000m * (1m + rate));

    [Theory]
    [MemberData(nameof(Annuities))]
    public void Is_proportional_to_the_balance(decimal balance, decimal rate, int periods)
    {
        var payment = Annuity.Payment(balance, rate, periods);

        Annuity.Payment(-balance, rate, periods).ShouldBe(-payment);
        Annuity.Payment(2m * balance, rate, periods).ShouldBeApproximately(2m * payment);
    }

    [Fact]
    public void A_long_term_at_a_high_rate_does_not_overflow()
    {
        // (1 + r)^n is far beyond decimal's range here; the payment is all but the interest alone.
        Annuity.Payment(1_000_000m, 1m, 1_000).ShouldBeApproximately(1_000_000m);
        Annuity.Payment(100_000m, 0.01m, 100_000).ShouldBeApproximately(1_000m);
    }

    [Fact]
    public void A_long_term_far_below_0_percent_does_not_overflow()
    {
        // (1 + r)^-n is far beyond decimal's range here; the debt all but melts away, so nearly nothing is paid.
        Annuity.Payment(1_000_000m, -0.5m, 1_000).ShouldBeApproximately(0m, 1_000_000m);
        Annuity.Payment(1_000m, -0.99m, 12).ShouldBeApproximately(0m, 1_000m);
    }

    [Theory]
    [MemberData(nameof(FewerThanOnePeriod))]
    public void Rejects_fewer_than_one_period(int periods)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Annuity.Payment(1_000m, 0.01m, periods));
        Should.Throw<ArgumentOutOfRangeException>(() => Annuity.Payment(1_000m, 0m, periods));
    }

    [Theory]
    [MemberData(nameof(RatesOfMinus100PercentOrLower))]
    public void Rejects_a_rate_of_minus_100_percent_or_lower(decimal rate) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Annuity.Payment(1_000m, rate, 12));
}
