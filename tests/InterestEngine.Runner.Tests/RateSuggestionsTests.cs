namespace InterestEngine.Runner.Tests;

// What history suggests for a page's rates: the suggested range of the chosen years, rounded to a tenth of a point; the
// euro area's figures where a country has too few years; a mortgage's follow-up rate by its fixed-rate period, in its
// convention; and a country's movement for the random futures, rounded to 0.05.
public class RateSuggestionsTests
{
    private static readonly HistoryChoice Dutch = new();

    public static TheoryData<Country, RateKind> EveryCountryAndKind =>
        [.. from country in RateHistory.Countries from kind in Enum.GetValues<RateKind>() select (country, kind)];

    public static TheoryData<Country> EveryCountry => [.. RateHistory.Countries];

    public static TheoryData<int?, RateKind?> MortgageKinds => new()
    {
        { null, null },
        { 0, null },
        { 1, RateKind.MortgageVariable },
        { 12, RateKind.MortgageVariable },
        { 13, RateKind.MortgageFixed1To5Years },
        { 60, RateKind.MortgageFixed1To5Years },
        { 61, RateKind.MortgageFixed5To10Years },
        { 120, RateKind.MortgageFixed5To10Years },
        { 121, RateKind.MortgageFixedOver10Years },
        { 360, RateKind.MortgageFixedOver10Years },
    };

    [Fact]
    public void Dutch_inflation_since_1999_suggests_0_2_to_4_4_percent()
    {
        var suggestion = RateSuggestions.Inflation(Dutch)!;

        suggestion.Kind.ShouldBe(RateKind.Inflation);
        suggestion.Country.ShouldBe(Country.Netherlands);
        (suggestion.FromYear, suggestion.ToYear, suggestion.Count).ShouldBe((1999, 2025, 27));
        (suggestion.Minimum, suggestion.Maximum).ShouldBe((0.002m, 0.044m));
        suggestion.Average.ShouldBe(RateHistory.Series(Country.Netherlands, RateKind.Inflation).Summarize().Average);
    }

    [Theory]
    [MemberData(nameof(EveryCountryAndKind))]
    public void A_suggestion_is_the_suggested_range_rounded_to_a_tenth_of_a_point(Country country, RateKind kind)
    {
        var suggestion = RateSuggestions.For(new HistoryChoice { Country = country }, kind);
        if (suggestion is null)
        {
            return;
        }

        var summary = RateHistory.Series(suggestion.Country, kind).Summarize();
        suggestion.Kind.ShouldBe(kind);
        (suggestion.FromYear, suggestion.ToYear, suggestion.Count).ShouldBe((summary.FromYear, summary.ToYear, summary.Count));
        suggestion.Average.ShouldBe(summary.Average);
        suggestion.Minimum.ShouldBe(Math.Round(summary.SuggestedRange.Minimum, 3, MidpointRounding.AwayFromZero));
        suggestion.Maximum.ShouldBe(Math.Round(summary.SuggestedRange.Maximum, 3, MidpointRounding.AwayFromZero));
    }

    [Theory]
    [MemberData(nameof(EveryCountryAndKind))]
    public void A_country_with_too_few_years_gets_the_euro_areas_figures(Country country, RateKind kind)
    {
        var own = RateHistory.Kinds(country).Contains(kind) ? RateHistory.Series(country, kind).Years.Count : 0;
        var euroArea = RateHistory.Series(Country.EuropeanUnion, kind).Years.Count;

        var suggestion = RateSuggestions.For(new HistoryChoice { Country = country }, kind)!;

        suggestion.Country.ShouldBe(own < RateSuggestions.FewestYears && euroArea > own ? Country.EuropeanUnion : country);
    }

    [Fact]
    public void A_rate_the_Netherlands_has_no_figures_of_comes_from_the_euro_area()
    {
        var suggestion = RateSuggestions.ConsumerCredit(Dutch)!;

        suggestion.Country.ShouldBe(Country.EuropeanUnion);
        suggestion.ShouldBe(RateSuggestions.ConsumerCredit(new HistoryChoice { Country = Country.EuropeanUnion }));
    }

    [Fact]
    public void A_span_counts_only_its_own_years()
    {
        var history = new HistoryChoice { FromYear = 2010, ToYear = 2025 };
        var summary = RateHistory.Series(Country.Netherlands, RateKind.Inflation).Summarize(2010, 2025);

        var suggestion = RateSuggestions.Inflation(history)!;

        (suggestion.FromYear, suggestion.ToYear, suggestion.Count).ShouldBe((2010, 2025, 16));
        suggestion.Minimum.ShouldBe(Math.Round(summary.SuggestedRange.Minimum, 3, MidpointRounding.AwayFromZero));
        suggestion.Maximum.ShouldBe(Math.Round(summary.SuggestedRange.Maximum, 3, MidpointRounding.AwayFromZero));
    }

    [Fact]
    public void The_euro_area_stands_in_over_the_same_span() =>
        RateSuggestions.ConsumerCredit(new HistoryChoice { FromYear = 2010, ToYear = 2020 })
            .ShouldBe(RateSuggestions.ConsumerCredit(new HistoryChoice { Country = Country.EuropeanUnion, FromYear = 2010, ToYear = 2020 }));

    [Fact]
    public void A_short_span_keeps_the_countrys_own_figures()
    {
        // Nine years of Dutch savings rates: too few, but the euro area has no more in the same span.
        var suggestion = RateSuggestions.Savings(new HistoryChoice { FromYear = 2017, ToYear = 2025 })!;

        suggestion.Country.ShouldBe(Country.Netherlands);
        suggestion.Count.ShouldBe(9);
    }

    [Fact]
    public void A_span_with_fewer_than_two_years_of_a_rate_suggests_nothing()
    {
        var history = new HistoryChoice { FromYear = 2000, ToYear = 2003 };

        RateSuggestions.Savings(history).ShouldBeNull();
        RateSuggestions.Inflation(history).ShouldNotBeNull();
    }

    [Fact]
    public void Savings_and_consumer_credit_are_their_kinds()
    {
        RateSuggestions.Savings(Dutch).ShouldBe(RateSuggestions.For(Dutch, RateKind.Savings));
        RateSuggestions.ConsumerCredit(Dutch).ShouldBe(RateSuggestions.For(Dutch, RateKind.ConsumerCredit));
        RateSuggestions.Inflation(Dutch).ShouldBe(RateSuggestions.For(Dutch, RateKind.Inflation));
    }

    [Theory]
    [MemberData(nameof(MortgageKinds))]
    public void A_fixed_rate_period_has_its_kind_of_mortgage_rate(int? months, RateKind? kind) =>
        RateSuggestions.MortgageKind(months).ShouldBe(kind);

    [Fact]
    public void A_follow_up_rate_comes_from_mortgages_fixed_as_long() =>
        RateSuggestions.MortgageFollowUp(Dutch, 120, AnnualRateConvention.Effective)
            .ShouldBe(RateSuggestions.For(Dutch, RateKind.MortgageFixed5To10Years));

    [Fact]
    public void A_nominal_follow_up_rate_compounds_to_the_effective_one()
    {
        var summary = RateHistory.Series(Country.Netherlands, RateKind.MortgageFixed5To10Years).Summarize();
        decimal Nominal(decimal effective) => 12 * AnnualRates.ToPeriodRate(effective, Period.Month, AnnualRateConvention.Effective);

        var suggestion = RateSuggestions.MortgageFollowUp(Dutch, 120, AnnualRateConvention.Nominal)!;

        suggestion.Minimum.ShouldBe(Math.Round(Nominal(summary.SuggestedRange.Minimum), 3, MidpointRounding.AwayFromZero));
        suggestion.Maximum.ShouldBe(Math.Round(Nominal(summary.SuggestedRange.Maximum), 3, MidpointRounding.AwayFromZero));
        suggestion.Average.ShouldBe(Nominal(summary.Average));
        suggestion.Average.ShouldBeLessThan(summary.Average);
    }

    [Fact]
    public void Without_a_fixed_rate_period_there_is_no_follow_up_rate()
    {
        RateSuggestions.MortgageFollowUp(Dutch, null, AnnualRateConvention.Nominal).ShouldBeNull();
        RateSuggestions.MortgageFollowUp(Dutch, 0, AnnualRateConvention.Nominal).ShouldBeNull();
    }

    [Fact]
    public void Inflation_ignores_the_convention() =>
        RateSuggestions.For(Dutch, RateKind.Inflation, AnnualRateConvention.Nominal).ShouldBe(RateSuggestions.Inflation(Dutch));

    [Fact]
    public void A_choice_with_problems_suggests_nothing()
    {
        HistoryChoice[] broken =
        [
            new() { Country = (Country)99 },
            new() { FromYear = 2010, ToYear = 2005 },
            new() { FromYear = 1990 },
        ];

        foreach (var history in broken)
        {
            history.Check("History").ShouldNotBeEmpty();
            RateSuggestions.Inflation(history).ShouldBeNull();
            RateSuggestions.MortgageFollowUp(history, 120, AnnualRateConvention.Nominal).ShouldBeNull();
            RateSuggestions.Movement(history).ShouldBeNull();
        }
    }

    [Fact]
    public void A_missing_choice_is_rejected()
    {
        Should.Throw<ArgumentNullException>(() => RateSuggestions.Inflation(null!));
        Should.Throw<ArgumentNullException>(() => RateSuggestions.Savings(null!));
        Should.Throw<ArgumentNullException>(() => RateSuggestions.ConsumerCredit(null!));
        Should.Throw<ArgumentNullException>(() => RateSuggestions.MortgageFollowUp(null!, 120, AnnualRateConvention.Nominal));
        Should.Throw<ArgumentNullException>(() => RateSuggestions.For(null!, RateKind.Savings));
        Should.Throw<ArgumentNullException>(() => RateSuggestions.Movement(null!));
    }

    [Fact]
    public void An_undefined_kind_is_rejected() =>
        Should.Throw<ArgumentOutOfRangeException>(() => RateSuggestions.For(Dutch, (RateKind)99));

    [Fact]
    public void Every_setting_is_a_new_one()
    {
        var suggestion = RateSuggestions.Inflation(Dutch)!;

        var setting = suggestion.ToSetting();

        (setting.Minimum, setting.Maximum).ShouldBe((suggestion.Minimum, suggestion.Maximum));
        suggestion.ToSetting().ShouldNotBeSameAs(setting);
    }

    [Fact]
    public void A_countrys_movement_pools_its_interest_rates_rounded_to_0_05()
    {
        var inflation = RateHistory.Series(Country.Netherlands, RateKind.Inflation);
        var pooled = MovementEstimate.Pooled(
            RateHistory.Kinds(Country.Netherlands).Where(kind => kind != RateKind.Inflation)
                .Select(kind => (inflation, RateHistory.Series(Country.Netherlands, kind))));

        var movement = RateSuggestions.Movement(Dutch)!;

        movement.Correlation.ShouldBe(Math.Round(pooled.Correlation * 20, MidpointRounding.AwayFromZero) / 20);
        movement.Persistence.ShouldBe(Math.Round(pooled.Persistence * 20, MidpointRounding.AwayFromZero) / 20);
    }

    [Fact]
    public void A_span_counts_for_the_movement_too()
    {
        var inflation = RateHistory.Series(Country.Netherlands, RateKind.Inflation);
        var pooled = MovementEstimate.Pooled(
            RateHistory.Kinds(Country.Netherlands).Where(kind => kind != RateKind.Inflation)
                .Select(kind => (inflation, RateHistory.Series(Country.Netherlands, kind))),
            2010,
            2025);

        var movement = RateSuggestions.Movement(new HistoryChoice { FromYear = 2010, ToYear = 2025 })!;

        movement.Correlation.ShouldBe(Math.Round(pooled.Correlation * 20, MidpointRounding.AwayFromZero) / 20);
        movement.Persistence.ShouldBe(Math.Round(pooled.Persistence * 20, MidpointRounding.AwayFromZero) / 20);
    }

    [Theory]
    [MemberData(nameof(EveryCountry))]
    public void Every_countrys_movement_comes_in_steps_of_0_05(Country country)
    {
        var movement = RateSuggestions.Movement(new HistoryChoice { Country = country })!;

        (movement.Correlation * 20 % 1).ShouldBe(0m);
        (movement.Persistence * 20 % 1).ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(EveryCountry))]
    public void A_country_without_interest_rates_moves_as_the_euro_area(Country country)
    {
        if (RateHistory.Kinds(country).Any(kind => kind != RateKind.Inflation))
        {
            return;
        }

        RateSuggestions.Movement(new HistoryChoice { Country = country })
            .ShouldBe(RateSuggestions.Movement(new HistoryChoice { Country = Country.EuropeanUnion }));
    }
}
