namespace InterestEngine.Plan.Tests;

public class MomentTests
{
    public static TheoryData<int> BeforeTheFirst => [0, -1];

    [Fact]
    public void Start_is_the_first_month() => Moment.Start.ShouldBe(Moment.Month(1));

    [Fact]
    public void The_first_year_starts_at_the_start() => Moment.Year(1).ShouldBe(Moment.Start);

    [Theory]
    [InlineData(2, 13)]
    [InlineData(3, 25)]
    [InlineData(31, 361)]
    public void A_year_starts_at_its_first_month(int year, int month) => Moment.Year(year).ShouldBe(Moment.Month(month));

    [Fact]
    public void Months_are_told_apart() => Moment.Month(2).ShouldNotBe(Moment.Month(3));

    [Fact]
    public void Never_is_no_month()
    {
        Moment.Never.ShouldBe(Moment.Never);
        Moment.Never.ShouldNotBe(Moment.Start);
        Moment.Never.ShouldNotBe(Moment.Month(int.MaxValue));
    }

    [Theory]
    [MemberData(nameof(BeforeTheFirst))]
    public void Rejects_a_month_before_the_first(int month) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Moment.Month(month));

    [Theory]
    [MemberData(nameof(BeforeTheFirst))]
    public void Rejects_a_year_before_the_first(int year) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Moment.Year(year));

    [Fact]
    public void Rejects_a_year_whose_first_month_is_beyond_the_largest_int() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Moment.Year(int.MaxValue));

    [Fact]
    public void Accepts_the_last_year_whose_first_month_fits() =>
        Moment.Year(178_956_971).ShouldBe(Moment.Month(2_147_483_641));

    [Fact]
    public void Moments_at_the_same_milestone_are_equal()
    {
        var goal = new Goal { Name = "Spaardoel", Accounts = [], Amount = 1_000m };

        Moment.At(goal).ShouldBe(Moment.At(goal));
        Moment.At(goal).ShouldNotBe(Moment.At(goal with { Name = "Ander doel" }));
        Moment.At(goal).ShouldNotBe(Moment.Start);
        Moment.At(goal).ShouldNotBe(Moment.Never);
    }

    [Fact]
    public void A_moment_at_a_milestone_requires_one() => Should.Throw<ArgumentNullException>(() => Moment.At(null!));
}
