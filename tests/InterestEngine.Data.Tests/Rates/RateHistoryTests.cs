namespace InterestEngine.Data.Tests.Rates;

// The history gives every country's series, one per kind of rate it has figures for, and how its interest rates moved
// with its inflation: per country, and pooled over every country but the euro area as a whole.
public class RateHistoryTests
{
    public static TheoryData<Country> AllCountries => [.. Enum.GetValues<Country>()];

    public static TheoryData<Country, RateKind> EverySeries => [.. RateCoverage.All];

    [Fact]
    public void The_countries_are_those_with_a_file() =>
        RateHistory.Countries.ShouldBe(RateCoverage.FirstYears.Keys.Order());

    [Fact]
    public void The_countries_come_in_the_order_of_the_enum() =>
        RateHistory.Countries.ShouldBe(RateHistory.Countries.Order());

    [Theory]
    [MemberData(nameof(AllCountries))]
    public void A_country_has_the_kinds_of_its_file(Country country) =>
        RateHistory.Kinds(country).ShouldBe(RateCoverage.FirstYears.TryGetValue(country, out var kinds) ? [.. kinds.Keys.Order()] : []);

    [Theory]
    [MemberData(nameof(AllCountries))]
    public void A_country_without_a_history_has_no_series(Country country)
    {
        if (RateHistory.Countries.Contains(country))
        {
            return;
        }

        Should.Throw<ArgumentException>(() => RateHistory.Series(country, RateKind.Inflation));
        Should.Throw<ArgumentException>(() => RateHistory.Movement(country, RateKind.Savings));
    }

    [Fact]
    public void The_Netherlands_has_no_series_of_consumer_credit()
    {
        RateHistory.Kinds(Country.Netherlands).ShouldNotContain(RateKind.ConsumerCredit);
        Should.Throw<ArgumentException>(() => RateHistory.Series(Country.Netherlands, RateKind.ConsumerCredit));
        Should.Throw<ArgumentException>(() => RateHistory.Movement(Country.Netherlands, RateKind.ConsumerCredit));
    }

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void A_series_is_of_its_country_and_kind(Country country, RateKind kind)
    {
        var series = RateHistory.Series(country, kind);

        series.Country.ShouldBe(country);
        series.Kind.ShouldBe(kind);
    }

    [Theory]
    [MemberData(nameof(EverySeries))]
    public void A_series_is_the_same_instance_every_time(Country country, RateKind kind) =>
        RateHistory.Series(country, kind).ShouldBeSameAs(RateHistory.Series(country, kind));

    [Fact]
    public void Undefined_values_are_rejected()
    {
        const Country country = (Country)999;
        const RateKind kind = (RateKind)999;

        Should.Throw<ArgumentOutOfRangeException>(() => RateHistory.Kinds(country));
        Should.Throw<ArgumentOutOfRangeException>(() => RateHistory.Series(country, RateKind.Inflation));
        Should.Throw<ArgumentOutOfRangeException>(() => RateHistory.Series(Country.Netherlands, kind));
        Should.Throw<ArgumentOutOfRangeException>(() => RateHistory.Movement(country, RateKind.Savings));
        Should.Throw<ArgumentOutOfRangeException>(() => RateHistory.Movement(Country.Netherlands, kind));
    }

    [Fact]
    public void A_countrys_movement_is_the_estimate_of_its_series()
    {
        var inflation = RateHistory.Series(Country.Netherlands, RateKind.Inflation);
        var mortgages = RateHistory.Series(Country.Netherlands, RateKind.MortgageFixed5To10Years);

        RateHistory.Movement(Country.Netherlands, RateKind.MortgageFixed5To10Years)
            .ShouldBe(MovementEstimate.Of(inflation, mortgages));
        RateHistory.Movement(Country.Netherlands, RateKind.MortgageFixed5To10Years, 2010, 2025)
            .ShouldBe(MovementEstimate.Of(inflation, mortgages, 2010, 2025));
    }

    [Fact]
    public void Inflation_has_no_movement_against_itself() =>
        Should.Throw<ArgumentException>(() => RateHistory.Movement(Country.Netherlands, RateKind.Inflation));

    [Fact]
    public void The_pooled_movement_takes_every_interest_rate_of_every_country_but_the_euro_area()
    {
        var pairs =
            from country in RateHistory.Countries
            where country != Country.EuropeanUnion
            from kind in RateHistory.Kinds(country)
            where kind != RateKind.Inflation
            select (RateHistory.Series(country, RateKind.Inflation), RateHistory.Series(country, kind));

        RateHistory.Movement().ShouldBe(MovementEstimate.Pooled(pairs));
        RateHistory.Movement(2010, 2025).ShouldBe(MovementEstimate.Pooled(pairs, 2010, 2025));
    }

    [Fact]
    public void The_default_movement_is_the_pooled_movement_of_every_year_to_steps_of_0_05()
    {
        var pooled = RateHistory.Movement();

        Math.Round(pooled.Correlation * 20m, MidpointRounding.AwayFromZero).ShouldBe(RateMovement.Default.Correlation * 20m);
        Math.Round(pooled.Persistence * 20m, MidpointRounding.AwayFromZero).ShouldBe(RateMovement.Default.Persistence * 20m);
    }

    [Fact]
    public void A_pooled_span_that_ends_before_it_starts_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => RateHistory.Movement(2020, 2010));
}
