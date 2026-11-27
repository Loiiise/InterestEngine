namespace InterestEngine.Runner.Tests;

// The estimate of a plan: 8 µs a month, plus 7 per pot, loan or debt, 3 per pension, 12 per mortgage, and 10 when taxed.
public class PlanEstimateTests
{
    [Fact]
    public void The_docs_example_costs_the_66_microseconds_a_month_measured() =>
        // 3 pots and loans, 1 pension, 2 mortgages, taxed; 200 runs plus 3 scenarios, 480 months.
        RunEstimate.For(WithRuns(PlanSettings.Example(), PlanSettings.DefaultRuns)).TotalSeconds.ShouldBe(203 * 480 * 66e-6, 1e-9);

    [Fact]
    public void Without_random_runs_the_example_counts_the_three_scenarios() =>
        RunEstimate.For(PlanSettings.Example()).TotalSeconds.ShouldBe(3 * 480 * 66e-6, 1e-9);

    [Fact]
    public void An_empty_plan_costs_the_base_and_its_taxes()
    {
        RunEstimate.For(WithRuns(new PlanSettings(), 200)).TotalSeconds.ShouldBe(203 * 480 * 18e-6, 1e-9);
        RunEstimate.For(WithRuns(new PlanSettings { Taxed = false }, 200)).TotalSeconds.ShouldBe(203 * 480 * 8e-6, 1e-9);
    }

    [Fact]
    public void Every_account_and_mortgage_adds_its_cost()
    {
        var plan = new PlanSettings
        {
            Taxed = false,
            Accounts =
            [
                new PotSetting { Id = "pot", Name = "Pot" },
                new DebtSetting { Id = "debt", Name = "Schuld", Owed = 1_000m, MonthlyRepayment = 50m },
                new PensionAccountSetting { Id = "pension", Name = "Lijfrente" },
            ],
            Homes = [new HomeSetting { Name = "Huis", Value = 300_000m, Mortgages = [new MortgageSetting { Name = "Bank", Principal = 200_000m }] }],
        };

        // 8 + 2 × 7 + 3 + 12 = 37 µs a month.
        RunEstimate.For(WithRuns(plan, 200)).TotalSeconds.ShouldBe(203 * 480 * 37e-6, 1e-9);
    }

    [Fact]
    public void A_plan_with_fixed_rates_counts_one_path() =>
        // One pot, untaxed: 15 µs a month, 24 months.
        RunEstimate.For(PlanSamples.Saver(ranged: false)).TotalSeconds.ShouldBe(24 * 15e-6, 1e-9);

    [Fact]
    public void The_example_needs_no_notice_with_its_random_runs_either() =>
        RunEstimate.TierOf(RunEstimate.For(WithRuns(PlanSettings.Example(), PlanSettings.DefaultRuns))).ShouldBe(EstimateTier.Quick);

    [Fact]
    public void A_thousand_runs_of_the_example_take_a_while() =>
        RunEstimate.TierOf(RunEstimate.For(WithRuns(PlanSettings.Example(), 1_000))).ShouldBe(EstimateTier.Long);

    private static PlanSettings WithRuns(PlanSettings plan, int runs)
    {
        plan.Scenarios.IncludeRandomRuns = true;
        plan.Scenarios.Runs = runs;
        return plan;
    }
}
