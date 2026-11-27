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

    public static TheoryData<double> DurationsAtOrBelowZero => [0, -1];

    [Fact]
    public void A_range_with_random_runs_counts_the_three_scenarios_and_every_run() =>
        // 1,000 runs plus 3 scenarios, 360 months, 8.5 µs a month.
        RunEstimate.For(WithRuns(new CompoundInterestSettings())).TotalSeconds.ShouldBe(1_003 * 360 * 8.5e-6, 1e-9);

    [Fact]
    public void A_range_without_random_runs_counts_the_three_scenarios() =>
        RunEstimate.For(new CompoundInterestSettings()).TotalSeconds.ShouldBe(3 * 360 * 8.5e-6, 1e-9);

    [Fact]
    public void Fixed_rates_count_one_path() =>
        RunEstimate.For(Samples.FixedCompound(years: 30)).TotalSeconds.ShouldBe(360 * 8.5e-6, 1e-9);

    [Fact]
    public void Taxes_make_a_pot_slower() =>
        RunEstimate.For(WithRuns(new CompoundInterestSettings { Taxed = true })).TotalSeconds.ShouldBe(1_003 * 360 * 10.6e-6, 1e-9);

    [Fact]
    public void Every_engine_has_its_own_cost()
    {
        RunEstimate.For(WithRuns(new MortgageSettings())).TotalSeconds.ShouldBe(1_003 * 360 * 17.0e-6, 1e-9);
        RunEstimate.For(WithRuns(new PensionSettings())).TotalSeconds.ShouldBe(1_003 * 45 * 19.5e-6, 1e-9);
        RunEstimate.For(WithRuns(new LoanSettings())).TotalSeconds.ShouldBe(60 * 9.6e-6, 1e-9);
    }

    [Fact]
    public void The_device_factor_scales_the_estimate() =>
        RunEstimate.For(WithRuns(new CompoundInterestSettings()), deviceFactor: 2.5).TotalSeconds.ShouldBe(2.5 * 1_003 * 360 * 8.5e-6, 1e-9);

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
    public void The_example_pages_need_no_notice_with_random_runs_either()
    {
        RunEstimate.TierOf(RunEstimate.For(WithRuns(new CompoundInterestSettings()))).ShouldBe(EstimateTier.Quick);
        RunEstimate.TierOf(RunEstimate.For(WithRuns(new MortgageSettings()))).ShouldBe(EstimateTier.Quick);
        RunEstimate.TierOf(RunEstimate.For(WithRuns(new PensionSettings()))).ShouldBe(EstimateTier.Quick);
        RunEstimate.TierOf(RunEstimate.For(WithRuns(new LoanSettings()))).ShouldBe(EstimateTier.Quick);
    }

    [Fact]
    public void Without_random_runs_the_example_pages_take_a_fraction_of_a_second()
    {
        RunEstimate.For(new CompoundInterestSettings()).ShouldBeLessThan(TimeSpan.FromSeconds(0.1));
        RunEstimate.For(new MortgageSettings()).ShouldBeLessThan(TimeSpan.FromSeconds(0.1));
        RunEstimate.For(new PensionSettings()).ShouldBeLessThan(TimeSpan.FromSeconds(0.1));
        RunEstimate.For(new LoanSettings()).ShouldBeLessThan(TimeSpan.FromSeconds(0.1));
    }

    [Fact]
    public void The_measured_factor_is_how_long_it_took_over_the_estimate() =>
        RunEstimate.MeasuredFactor(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(25)).ShouldBe(2.5, 1e-12);

    [Fact]
    public void The_measured_factor_stays_within_its_limits()
    {
        RunEstimate.MeasuredFactor(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(1)).ShouldBe(RunEstimate.LowestFactor);
        RunEstimate.MeasuredFactor(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1_000)).ShouldBe(RunEstimate.HighestFactor);
    }

    [Fact]
    public void A_development_build_a_hundred_times_slower_is_measured_as_it_is() =>
        RunEstimate.MeasuredFactor(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(100)).ShouldBe(100, 1e-12);

    [Fact]
    public void An_estimate_of_nothing_measures_no_factor() =>
        Test.Throws<ArgumentOutOfRangeException>(() => RunEstimate.MeasuredFactor(TimeSpan.Zero, TimeSpan.FromSeconds(1)));

    [Fact]
    public void The_factor_of_a_calculation_under_way_is_its_time_over_the_estimate_of_what_it_did()
    {
        // The three scenarios and 7 runs of 360 months at 8.5 µs a month took 0.459 s: 10 × 360 × 8.5 µs = 30.6 ms, 15 times.
        var progress = new RunProgress<CompoundInterestReport>(7, 1_000, TimeSpan.FromSeconds(0.459), null);

        RunEstimate.MeasuredFactor(WithRuns(new CompoundInterestSettings()), progress).ShouldBe(15, 1e-9);
    }

    [Fact]
    public void The_factor_of_a_calculation_under_way_needs_its_settings_and_progress()
    {
        var progress = new RunProgress<CompoundInterestReport>(1, 10, TimeSpan.FromSeconds(1), null);

        Test.Throws<ArgumentNullException>(() => RunEstimate.MeasuredFactor(null!, progress));
        Test.Throws<ArgumentNullException>(() => RunEstimate.MeasuredFactor<CompoundInterestReport>(new CompoundInterestSettings(), null!));
    }

    [Fact]
    public void Measuring_the_device_gives_a_factor_within_the_limits() =>
        RunEstimate.MeasureDevice(TimeSpan.FromMilliseconds(20)).ShouldBeInRange(RunEstimate.LowestFactor, RunEstimate.HighestFactor);

    [Fact]
    public void Measuring_the_device_takes_about_as_long_as_asked()
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();

        RunEstimate.MeasureDevice(TimeSpan.FromMilliseconds(30));

        elapsed.Elapsed.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(30));
    }

    [Theory]
    [MemberData(nameof(DurationsAtOrBelowZero))]
    public void A_measurement_of_no_time_is_rejected(double milliseconds) =>
        Test.Throws<ArgumentOutOfRangeException>(() => RunEstimate.MeasureDevice(TimeSpan.FromMilliseconds(milliseconds)));

    private static TSettings WithRuns<TSettings>(TSettings settings)
        where TSettings : IEngineSettings
    {
        settings.Scenarios.IncludeRandomRuns = true;
        return settings;
    }
}
