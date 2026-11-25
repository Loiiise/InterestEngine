namespace InterestEngine.Runner.Tests;

// The estimate next to the Calculate button, and the notice that goes with it.
public class RunEstimateTests
{
    public static TheoryData<double, EstimateTier> Tiers => new()
    {
        { 0, EstimateTier.Quick },
        { 15, EstimateTier.Quick },
        { 15.001, EstimateTier.Long },
        { 90, EstimateTier.Long },
        { 90.001, EstimateTier.TooLong },
        { 600, EstimateTier.TooLong },
    };

    public static TheoryData<double> FactorsAtOrBelowZero => [0, -1];

    [Fact]
    public void A_range_counts_the_three_scenarios_and_every_run() =>
        // 1,000 runs plus 3 scenarios, 360 months, 8.5 µs a month.
        RunEstimate.For(new CompoundInterestSettings()).TotalSeconds.ShouldBe(1_003 * 360 * 8.5e-6, 1e-9);

    [Fact]
    public void Fixed_rates_count_one_path() =>
        RunEstimate.For(Samples.FixedCompound(years: 30)).TotalSeconds.ShouldBe(360 * 8.5e-6, 1e-9);

    [Fact]
    public void Taxes_make_a_pot_slower() =>
        RunEstimate.For(new CompoundInterestSettings { Taxed = true }).TotalSeconds.ShouldBe(1_003 * 360 * 10.6e-6, 1e-9);

    [Fact]
    public void Every_engine_has_its_own_cost()
    {
        RunEstimate.For(new MortgageSettings()).TotalSeconds.ShouldBe(1_003 * 360 * 17.0e-6, 1e-9);
        RunEstimate.For(new PensionSettings()).TotalSeconds.ShouldBe(1_003 * 45 * 19.5e-6, 1e-9);
        RunEstimate.For(new LoanSettings()).TotalSeconds.ShouldBe(60 * 9.6e-6, 1e-9);
    }

    [Fact]
    public void The_device_factor_scales_the_estimate() =>
        RunEstimate.For(new CompoundInterestSettings(), deviceFactor: 2.5).TotalSeconds.ShouldBe(2.5 * 1_003 * 360 * 8.5e-6, 1e-9);

    [Theory]
    [MemberData(nameof(FactorsAtOrBelowZero))]
    public void A_device_factor_at_or_below_zero_is_rejected(double factor) =>
        Test.Throws<ArgumentOutOfRangeException>(() => RunEstimate.For(new CompoundInterestSettings(), factor));

    [Fact]
    public void Settings_are_required() => Test.Throws<ArgumentNullException>(() => RunEstimate.For(null!));

    [Theory]
    [MemberData(nameof(Tiers))]
    public void A_limit_belongs_to_the_quicker_tier(double seconds, EstimateTier tier) =>
        RunEstimate.TierOf(TimeSpan.FromSeconds(seconds)).ShouldBe(tier);

    [Fact]
    public void The_example_pages_need_no_notice()
    {
        RunEstimate.TierOf(RunEstimate.For(new CompoundInterestSettings())).ShouldBe(EstimateTier.Quick);
        RunEstimate.TierOf(RunEstimate.For(new MortgageSettings())).ShouldBe(EstimateTier.Quick);
        RunEstimate.TierOf(RunEstimate.For(new PensionSettings())).ShouldBe(EstimateTier.Quick);
        RunEstimate.TierOf(RunEstimate.For(new LoanSettings())).ShouldBe(EstimateTier.Quick);
    }

    [Fact]
    public void The_measured_factor_is_how_long_it_took_over_the_estimate() =>
        RunEstimate.MeasuredFactor(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(25)).ShouldBe(2.5, 1e-12);

    [Fact]
    public void The_measured_factor_stays_within_its_limits()
    {
        RunEstimate.MeasuredFactor(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(1)).ShouldBe(RunEstimate.LowestFactor);
        RunEstimate.MeasuredFactor(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(100)).ShouldBe(RunEstimate.HighestFactor);
    }

    [Fact]
    public void An_estimate_of_nothing_measures_no_factor() =>
        Test.Throws<ArgumentOutOfRangeException>(() => RunEstimate.MeasuredFactor(TimeSpan.Zero, TimeSpan.FromSeconds(1)));
}
