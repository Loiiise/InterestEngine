namespace InterestEngine.Core.Tests;

// The extension points future engines build on, exercised through test-only engines.
public class ExtensionHookTests
{
    public static TheoryData<decimal, decimal, int> Contributions => Grid.Of(
        [50m, -10m],
        [0m, 0.05m],
        [1, 24]);

    [Fact]
    public void A_scheduled_adjustment_is_applied_every_period()
    {
        var results = new ContributionEngine(Engines.Options(0.1m), contribution: 100m).CalculatePeriods(1_000m, 2);

        results.Select(r => r.Adjustment.Nominal).ShouldBe([100m, 100m]);
        results.Select(r => r.Interest.Nominal).ShouldBe([110m, 131m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([1_210m, 1_441m]);
        results.Select(r => r.TotalAdjustments.Nominal).ShouldBe([100m, 200m]);
    }

    [Theory]
    [MemberData(nameof(Contributions))]
    public void Scheduled_contributions_grow_like_an_annuity_due(decimal contribution, decimal rate, int periods)
    {
        var result = new ContributionEngine(Engines.Options(rate), contribution).CalculateFinal(1_000m, periods);

        var growth = Oracle.Compound(1_000m, rate, periods);
        var contributions = Oracle.DepositsAtStart(contribution, rate, periods);
        result.ClosingBalance.Nominal.ShouldBeApproximately(
            growth + contributions,
            Math.Abs(growth) + Math.Abs(contributions));
    }

    [Fact]
    public void The_context_describes_the_period_before_it_is_calculated()
    {
        var engine = new ContributionEngine(Engines.Options(0.1m, inflationRate: 0.02m), contribution: 100m);

        var results = engine.CalculatePeriods(1_000m,
        [
            new PeriodInput(),
            new PeriodInput { InterestRate = Rate.Fixed(0.2m) },
        ]);

        engine.Contexts.Count.ShouldBe(2);

        var first = engine.Contexts[0];
        first.PeriodNumber.ShouldBe(1);
        first.OpeningBalance.ShouldBe(1_000m);
        first.InterestRate.ShouldBe(0.1m);
        first.InflationRate.ShouldBe(0.02m);
        first.Previous.ShouldBeNull();

        var second = engine.Contexts[1];
        second.PeriodNumber.ShouldBe(2);
        second.OpeningBalance.ShouldBe(1_210m);
        second.InterestRate.ShouldBe(0.2m);
        second.InflationRate.ShouldBe(0.02m);
        second.Previous.ShouldBeSameAs(results[0]);
    }

    [Fact]
    public void Scheduled_and_passed_in_adjustments_add_up()
    {
        var simulation = new ContributionEngine(Engines.Options(0.1m), contribution: 100m).StartSimulation(1_000m);

        simulation.Adjust(50m);
        var result = simulation.Next(new PeriodInput { AdjustmentAtStart = 25m, AdjustmentAtEnd = -10m });

        result.Adjustment.Nominal.ShouldBe(165m);
        result.Interest.Nominal.ShouldBe(117.5m);
        result.ClosingBalance.Nominal.ShouldBe(1_282.5m);
    }

    [Fact]
    public void The_context_reports_the_adjustments_passed_in()
    {
        var engine = new ContributionEngine(Engines.Options(0.1m), contribution: 100m);
        var simulation = engine.StartSimulation(1_000m);

        simulation.Adjust(50m);
        simulation.Next(new PeriodInput { AdjustmentAtStart = 25m, AdjustmentAtEnd = -10m });

        engine.Contexts.Single().PassedInAdjustment.ShouldBe(new PeriodAdjustment(AtStart: 75m, AtEnd: -10m));
    }

    [Fact]
    public void Adjustments_passed_in_only_count_for_their_own_period()
    {
        var engine = new ContributionEngine(Engines.Options(0.1m), contribution: 100m);
        var simulation = engine.StartSimulation(1_000m);

        simulation.Adjust(50m);
        simulation.Next();
        simulation.Next();

        engine.Contexts.Select(context => context.PassedInAdjustment)
            .ShouldBe([new PeriodAdjustment(AtStart: 50m, AtEnd: 0m), PeriodAdjustment.None]);
    }

    [Fact]
    public void CreateResult_is_given_the_context_and_the_scheduled_adjustment_of_the_period()
    {
        var engine = new ContributionEngine(Engines.Options(0.1m), contribution: 100m);

        var results = engine.CalculatePeriods(1_000m, 2);

        engine.CreatedResults.Count.ShouldBe(2);
        for (var index = 0; index < results.Count; index++)
        {
            var (figures, context, scheduled) = engine.CreatedResults[index];
            context.ShouldBeSameAs(engine.Contexts[index]);
            scheduled.ShouldBe(new PeriodAdjustment(AtStart: 100m, AtEnd: 0m));
            Figures(figures).ShouldBe(Figures(results[index]));
        }
    }

    [Fact]
    public void A_scheduled_adjustment_at_the_end_is_applied_after_interest()
    {
        var result = new InterestOnlyLoanEngine(Engines.Options(0.1m)).CalculateFinal(1_000m, 3);

        result.Interest.Nominal.ShouldBe(100m);
        result.Adjustment.Nominal.ShouldBe(-100m);
        result.ClosingBalance.Nominal.ShouldBe(1_000m);
        result.TotalInterest.Nominal.ShouldBe(300m);
    }

    [Fact]
    public void CreateResult_turns_the_figures_into_the_engines_own_result()
    {
        var results = new ContributionEngine(Engines.Options(0.1m), contribution: 100m).CalculatePeriods(1_000m, 3);
        var figures = Engines.Standard(0.1m).CalculatePeriods(
            1_000m,
            Enumerable.Repeat(new PeriodInput { AdjustmentAtStart = 100m }, 3).ToArray());

        for (var index = 0; index < results.Count; index++)
        {
            results[index].ScheduledContribution.ShouldBe(100m);
            Figures(results[index]).ShouldBe(Figures(figures[index]));
        }
    }

    private static object Figures(PeriodResult result) =>
        new
        {
            result.PeriodNumber,
            result.InterestRate,
            result.InflationRate,
            result.RealInterestRate,
            result.PriceIndex,
            result.OpeningBalance,
            result.Adjustment,
            result.Interest,
            result.ClosingBalance,
            result.TotalAdjustments,
            result.TotalInterest,
        };
}
