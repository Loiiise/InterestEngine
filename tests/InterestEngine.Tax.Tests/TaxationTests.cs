namespace InterestEngine.Tax.Tests;

// A taxation names the calendar years of a calculation and holds the person's situation; it is checked with its system
// when an engine is created.
public class TaxationTests
{
    private static readonly Taxation Valid = new() { System = new TaxSystem(), StartYear = 2026 };

    // The start year, a year of the calculation, and its calendar year.
    public static TheoryData<int, int, int> CalendarYears => new()
    {
        { 2026, 1, 2026 },
        { 2026, 2, 2027 },
        { 2026, 4, 2029 },
        { 2026, 30, 2055 },
        { 1, 1, 1 },
    };

    public static TheoryData<int> YearsBelow1 => [0, -1, int.MinValue];

    [Fact]
    public void A_taxation_has_no_incomes_state_pension_or_accrual_unless_set()
    {
        Valid.Income.ShouldBeEmpty();
        Valid.StatePensionYear.ShouldBeNull();
        Valid.PensionAccrual.ShouldBe(0m);
    }

    [Theory]
    [MemberData(nameof(CalendarYears))]
    public void Year_n_of_the_calculation_is_the_start_year_plus_n_minus_1(int startYear, int year, int calendarYear) =>
        (Valid with { StartYear = startYear }).CalendarYear(year).ShouldBe(calendarYear);

    [Theory]
    [MemberData(nameof(YearsBelow1))]
    public void A_year_of_the_calculation_below_1_is_rejected(int year) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Valid.CalendarYear(year));

    [Fact]
    public void Without_a_state_pension_year_the_person_never_reaches_the_age()
    {
        Valid.AtStatePensionAge(2026).ShouldBeFalse();
        Valid.AtStatePensionAge(2100).ShouldBeFalse();
    }

    [Fact]
    public void The_state_pension_age_applies_from_the_state_pension_year_on()
    {
        var taxation = Valid with { StatePensionYear = 2051 };

        taxation.AtStatePensionAge(2050).ShouldBeFalse();
        taxation.AtStatePensionAge(2051).ShouldBeTrue();
        taxation.AtStatePensionAge(2060).ShouldBeTrue();
    }

    [Fact]
    public void A_valid_taxation_passes() =>
        Should.NotThrow(() => (Valid with
        {
            System = Dutch2026.System,
            Income = [new Income { Amount = 65_000m, UntilYear = 2050 }, new Income { FromYear = 2051, Amount = 28_000m }],
            StatePensionYear = 2051,
            PensionAccrual = 1_200m,
        }).Validate());

    [Fact]
    public void Incomes_may_overlap() =>
        Should.NotThrow(() => (Valid with
        {
            Income = [new Income { Amount = 40_000m }, new Income { FromYear = 2030, Amount = 10_000m }],
        }).Validate());

    [Fact]
    public void Reports_the_name_of_the_parameter() =>
        Should.Throw<ArgumentOutOfRangeException>(() => (Valid with { StartYear = 0 }).Validate("options"))
            .ParamName.ShouldBe("options");

    [Fact]
    public void Requires_a_system() => Should.Throw<ArgumentException>(() => (Valid with { System = null! }).Validate());

    [Theory]
    [MemberData(nameof(YearsBelow1))]
    public void Rejects_a_start_year_below_1(int year) =>
        Should.Throw<ArgumentOutOfRangeException>(() => (Valid with { StartYear = year }).Validate());

    [Fact]
    public void Rejects_a_state_pension_year_below_1() =>
        Should.Throw<ArgumentOutOfRangeException>(() => (Valid with { StatePensionYear = 0 }).Validate());

    [Fact]
    public void Rejects_a_negative_pension_accrual() =>
        Should.Throw<ArgumentOutOfRangeException>(() => (Valid with { PensionAccrual = -1m }).Validate());

    [Fact]
    public void Rejects_a_missing_list_of_incomes() =>
        Should.Throw<ArgumentException>(() => (Valid with { Income = null! }).Validate());

    [Fact]
    public void Rejects_a_missing_income() =>
        Should.Throw<ArgumentException>(() => (Valid with { Income = [null!] }).Validate());

    [Fact]
    public void Rejects_a_negative_income() =>
        Should.Throw<ArgumentOutOfRangeException>(() => (Valid with { Income = [new Income { Amount = -1m }] }).Validate());

    [Fact]
    public void Rejects_an_income_that_ends_before_it_starts() =>
        Should.Throw<ArgumentException>(() => (Valid with
        {
            Income = [new Income { FromYear = 2030, UntilYear = 2029, Amount = 1m }],
        }).Validate());

    [Fact]
    public void Rejects_an_income_year_below_1() =>
        Should.Throw<ArgumentOutOfRangeException>(() => (Valid with
        {
            Income = [new Income { FromYear = 0, Amount = 1m }],
        }).Validate());

    [Fact]
    public void Rejects_an_invalid_system() =>
        Should.Throw<ArgumentException>(() => (Valid with
        {
            System = new TaxSystem { IncomeTax = [Dutch2026.IncomeTax, Dutch2026.IncomeTax] },
        }).Validate());

    [Fact]
    public void Rejects_a_value_of_the_system_out_of_range() =>
        Should.Throw<ArgumentOutOfRangeException>(() => (Valid with
        {
            System = new TaxSystem { Savings = [Dutch2026.Box3Savings with { Allowance = -1m }] },
        }).Validate());
}
