namespace InterestEngine.Tax.Tests;

// Rules and incomes apply from their first calendar year up to and including their last; a missing year is no limit.
public class YearRangeTests
{
    // The first year, the last year, a calendar year, and whether it applies in that year.
    public static TheoryData<int?, int?, int, bool> Ranges => new()
    {
        { null, null, 1, true },
        { null, null, 2026, true },
        { 2026, null, 2025, false },
        { 2026, null, 2026, true },
        { 2026, null, 2100, true },
        { null, 2028, 1, true },
        { null, 2028, 2028, true },
        { null, 2028, 2029, false },
        { 2026, 2028, 2025, false },
        { 2026, 2028, 2026, true },
        { 2026, 2028, 2027, true },
        { 2026, 2028, 2028, true },
        { 2026, 2028, 2029, false },
        { 2026, 2026, 2026, true },
    };

    [Theory]
    [MemberData(nameof(Ranges))]
    public void An_income_applies_from_its_first_year_up_to_and_including_its_last(
        int? from,
        int? until,
        int year,
        bool applies) =>
        new Income { FromYear = from, UntilYear = until, Amount = 1m }.AppliesIn(year).ShouldBe(applies);

    [Theory]
    [MemberData(nameof(Ranges))]
    public void Every_kind_of_rule_applies_the_same_way(int? from, int? until, int year, bool applies)
    {
        IYearRange[] rules =
        [
            new IncomeTax { FromYear = from, UntilYear = until, Brackets = Brackets.Empty },
            new OwnHomeTax { FromYear = from, UntilYear = until },
            new CapitalTax { FromYear = from, UntilYear = until, Base = CapitalTaxBase.Wealth, Brackets = Brackets.Empty },
        ];

        rules.ShouldAllBe(rule => rule.AppliesIn(year) == applies);
    }

    [Fact]
    public void A_rule_applies_every_year_unless_set()
    {
        var rule = new CapitalTax { Base = CapitalTaxBase.Wealth, Brackets = Brackets.Empty };

        rule.FromYear.ShouldBeNull();
        rule.UntilYear.ShouldBeNull();
    }

    [Fact]
    public void Requires_a_range() => Should.Throw<ArgumentNullException>(() => ((IYearRange)null!).AppliesIn(2026));
}
