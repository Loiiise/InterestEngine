namespace InterestEngine.Pension.Tests;

// Every accumulation year after the first, a linked contribution is last year's times 1 + the annual increase and times
// 1 + the linkage × the inflation of the year before. 10 % inflation on round numbers keeps the hand-checked values
// exact. The payouts don't follow inflation themselves: they stay the annuity of what the pot holds.
public class InflationLinkageTests
{
    public static TheoryData<decimal> LinkagesFromZeroToOne => [0m, 0.5m, 1m];

    public static TheoryData<decimal> LinkagesOutsideZeroToOne =>
        [-0.0001m, 1.0001m, -1m, 2m, decimal.MinValue, decimal.MaxValue];

    public static TheoryData<decimal> Increases => [0m, 0.03m, -0.05m];

    public static TheoryData<decimal, decimal, decimal> GrowingAnnuities => Grid.Of(
        [0m, 0.03m, 0.07m],
        [0.02m, -0.01m],
        [0.5m, 1m]);

    public static TheoryData<decimal, int> OrderingRuns => Grid.Of([0.5m, 1m], [1, 10]);

    [Fact]
    public void The_linkage_is_0_unless_set() =>
        new PensionOptions { AnnualInterestRate = Rate.Fixed(0.05m), AccumulationYears = 10, PayoutYears = 10 }
            .ContributionInflationLinkage.ShouldBe(0m);

    [Theory]
    [MemberData(nameof(LinkagesFromZeroToOne))]
    public void A_linkage_from_0_to_1_is_accepted(decimal linkage) =>
        new PensionCalculator(Pensions.Options(0.05m, 10, 10, 1_000m, contributionInflationLinkage: linkage))
            .Options.ContributionInflationLinkage.ShouldBe(linkage);

    [Theory]
    [MemberData(nameof(LinkagesOutsideZeroToOne))]
    public void A_linkage_outside_0_to_1_is_rejected(decimal linkage) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new PensionCalculator(Pensions.Options(0.05m, 10, 10, 1_000m, contributionInflationLinkage: linkage)));

    [Fact]
    public void The_scenario_calculator_checks_the_linkage_too() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new ScenarioPensionCalculator(Pensions.Options(0.05m, 10, 10, 1_000m, contributionInflationLinkage: 1.5m)));

    [Fact]
    public void An_unlinked_contribution_ignores_inflation() =>
        Linked(0m, annualInflationRate: 0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 100m, 100m]);

    [Fact]
    public void A_fully_linked_contribution_rises_by_the_inflation_of_the_year_before() =>
        Linked(1m, annualInflationRate: 0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 110m, 121m]);

    [Fact]
    public void A_half_linked_contribution_rises_by_half_the_inflation() =>
        Linked(0.5m, annualInflationRate: 0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 105m, 110.25m]);

    [Fact]
    public void The_increase_and_the_linked_inflation_multiply() =>
        Linked(1m, annualInflationRate: 0.1m, annualContributionIncrease: 0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 121m, 146.41m]);

    [Fact]
    public void A_linked_contribution_follows_the_inflation_of_each_year() =>
        Linked(1m, accumulationYears: 4).CalculatePeriods(0m, Inflation(0.1m, 0m, 0.2m, 0m))
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 110m, 110m, 132m]);

    [Fact]
    public void Deflation_lowers_a_linked_contribution() =>
        Linked(1m, annualInflationRate: -0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 90m, 81m]);

    [Fact]
    public void A_fully_linked_contribution_is_worth_the_same_every_year()
    {
        // The price index is 1, 1.1 and 1.21 at the start of the three years.
        var results = Linked(1m, annualInflationRate: 0.1m).CalculatePeriods(0m, 3);

        results.Select(r => r.Contribution).ShouldBe(
            [new Amount(100m, 100m), new Amount(110m, 100m), new Amount(121m, 100m)]);
        results[^1].TotalContributions.ShouldBe(new Amount(331m, 300m));
    }

    [Theory]
    [MemberData(nameof(Increases))]
    public void A_fully_linked_contribution_keeps_its_real_value(decimal increase)
    {
        var results = Linked(1m, accumulationYears: 6, annualContributionIncrease: increase)
            .CalculatePeriods(0m, Inflation(0.02m, 0.05m, -0.01m, 0.1m, 0.03m, 0m));

        for (var year = 0; year < results.Count; year++)
        {
            results[year].Contribution.Real.ShouldBeApproximately(100m * DecimalMath.Pow(1m + increase, year));
        }
    }

    [Fact]
    public void A_partly_linked_contribution_loses_real_value_more_slowly_than_an_unlinked_one()
    {
        var unlinked = Linked(0m, annualInflationRate: 0.05m, accumulationYears: 10).CalculatePeriods(0m, 10);
        var halfLinked = Linked(0.5m, annualInflationRate: 0.05m, accumulationYears: 10).CalculatePeriods(0m, 10);
        var fullyLinked = Linked(1m, annualInflationRate: 0.05m, accumulationYears: 10).CalculatePeriods(0m, 10);

        for (var year = 1; year < 10; year++)
        {
            unlinked[year].Contribution.Real.ShouldBeLessThan(halfLinked[year].Contribution.Real);
            halfLinked[year].Contribution.Real.ShouldBeLessThan(fullyLinked[year].Contribution.Real);
        }
    }

    [Fact]
    public void With_fixed_inflation_full_linkage_works_like_an_increase_equal_to_the_inflation()
    {
        var linked = Linked(
                1m,
                annualInflationRate: 0.02m,
                accumulationYears: 20,
                payoutYears: 10,
                annualInterestRate: 0.05m)
            .CalculatePeriods(1_000m, 30);
        var increased = Linked(
                0m,
                annualInflationRate: 0.02m,
                accumulationYears: 20,
                payoutYears: 10,
                annualContributionIncrease: 0.02m,
                annualInterestRate: 0.05m)
            .CalculatePeriods(1_000m, 30);

        for (var year = 0; year < 30; year++)
        {
            linked[year].Contribution.Nominal.ShouldBeApproximately(increased[year].Contribution.Nominal);
            linked[year].Payout.Nominal.ShouldBeApproximately(increased[year].Payout.Nominal);
            linked[year].ClosingBalance.Nominal.ShouldBeApproximately(increased[year].ClosingBalance.Nominal);
        }
    }

    [Theory]
    [MemberData(nameof(GrowingAnnuities))]
    public void The_pot_at_the_pension_date_grows_like_a_growing_annuity_due(
        decimal rate,
        decimal inflation,
        decimal linkage)
    {
        var result = Linked(
                linkage,
                annualInflationRate: inflation,
                accumulationYears: 25,
                annualContributionIncrease: 0.01m,
                annualInterestRate: rate)
            .CalculateFinal(1_000m, 25);

        var growth = 1.01m * (1m + linkage * inflation) - 1m;
        result.ClosingBalance.Nominal.ShouldBeApproximately(
            PensionOracle.PotAtPensionDate(1_000m, 100m, growth, rate, 25));
    }

    [Fact]
    public void Linked_contributions_stop_at_the_pension_date()
    {
        var results = Linked(1m, annualInflationRate: 0.1m, accumulationYears: 2, payoutYears: 3)
            .CalculatePeriods(0m, 5);

        results.Select(r => r.Contribution.Nominal).ShouldBe([100m, 110m, 0m, 0m, 0m]);
        results.Select(r => r.TotalContributions.Nominal).ShouldBe([100m, 210m, 210m, 210m, 210m]);
    }

    [Fact]
    public void Without_accumulation_years_the_linkage_changes_nothing()
    {
        var linked = Linked(1m, annualInflationRate: 0.03m, accumulationYears: 0, payoutYears: 5, annualInterestRate: 0.05m);
        var unlinked = Linked(0m, annualInflationRate: 0.03m, accumulationYears: 0, payoutYears: 5, annualInterestRate: 0.05m);

        linked.CalculatePeriods(10_000m, 5).ShouldBe(unlinked.CalculatePeriods(10_000m, 5));
    }

    [Fact]
    public void The_payouts_stay_the_annuity_of_the_pot()
    {
        var results = Linked(
                1m,
                annualInflationRate: 0.02m,
                accumulationYears: 10,
                payoutYears: 15,
                contribution: 1_000m,
                annualInterestRate: 0.05m)
            .CalculatePeriods(5_000m, 25);

        var first = results[10].Payout.Nominal;
        first.ShouldBeApproximately(Oracle.AnnuityPayment(results[9].ClosingBalance.Nominal, 0.05m, 15));

        // With a constant return the payout stays the same: it doesn't rise with inflation.
        foreach (var result in results.Skip(10))
        {
            result.Payout.Nominal.ShouldBeApproximately(first);
        }
    }

    [Fact]
    public void Both_routes_take_the_same_linked_contributions()
    {
        var results = Linked(
                0.5m,
                accumulationYears: 5,
                payoutYears: 3,
                annualContributionIncrease: 0.02m,
                annualInterestRate: 0.05m)
            .CalculatePeriods(1_000m, Inflation(0.02m, 0.05m, 0.1m, -0.01m, 0.03m, 0.02m, 0.04m, 0m));

        results[1].Contribution.Nominal.ShouldBe(100m * 1.02m * 1.01m);
        foreach (var result in results)
        {
            result.Alternative.ShouldBe(Pensions.PensionPot(result));
        }
    }

    [Fact]
    public void Adjustments_passed_in_do_not_follow_inflation()
    {
        var simulation = Linked(1m, annualInflationRate: 0.1m).StartSimulation(0m);

        simulation.Next();
        simulation.Adjust(500m);
        var second = simulation.Next();
        var third = simulation.Next();

        second.Contribution.Nominal.ShouldBe(110m);
        second.Adjustment.Nominal.ShouldBe(610m);
        third.Contribution.Nominal.ShouldBe(121m);
        third.Adjustment.Nominal.ShouldBe(121m);
    }

    [Fact]
    public void Without_inflation_the_linkage_changes_nothing()
    {
        var linked = Linked(1m, accumulationYears: 10, payoutYears: 5, annualContributionIncrease: 0.02m, annualInterestRate: 0.05m);
        var unlinked = Linked(0m, accumulationYears: 10, payoutYears: 5, annualContributionIncrease: 0.02m, annualInterestRate: 0.05m);

        linked.CalculatePeriods(1_000m, 15).ShouldBe(unlinked.CalculatePeriods(1_000m, 15));
    }

    [Fact]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods()
    {
        var calculator = Consistent();

        calculator.CalculateFinal(10_000m, 25).ShouldBe(calculator.CalculatePeriods(10_000m, 25)[^1]);
    }

    [Fact]
    public void A_step_by_step_simulation_equals_CalculatePeriods()
    {
        var calculator = Consistent();
        var simulation = calculator.StartSimulation(10_000m);

        for (var year = 0; year < 25; year++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(10_000m, 25));
    }

    [Fact]
    public void Each_scenario_raises_the_contribution_by_its_own_inflation()
    {
        var options = new PensionOptions
        {
            AnnualInterestRate = Rate.Range(0.02m, 0.1m),
            AnnualInflationRate = Rate.Range(0.01m, 0.03m),
            AccumulationYears = 3,
            PayoutYears = 2,
            Contribution = 1_000m,
            ContributionInflationLinkage = 1m,
        };

        var results = Pensions.Scenarios(options).CalculatePeriods(10_000m, 3);

        results.Select(r => r.Minimum.Contribution.Nominal).ShouldBe([1_000m, 1_030m, 1_060.9m]);
        results.Select(r => r.Maximum.Contribution.Nominal).ShouldBe([1_000m, 1_010m, 1_020.1m]);
        results.Select(r => r.Average.Contribution.Nominal).ShouldBe([1_000m, 1_020m, 1_040.4m]);
        results.Select(r => r.Random.Contribution.Nominal).ShouldBe([1_000m, 1_015m, 1_030.225m]);
    }

    [Fact]
    public void Every_random_run_raises_the_contribution_by_its_own_inflation()
    {
        var calculator = new ScenarioPensionCalculator(
            Pensions.Options(0.05m, 3, 1, 100m, contributionInflationLinkage: 1m) with
            {
                AnnualInflationRate = Rate.Range(0m, 0.1m),
            },
            new StubRandomSource(0.2m, 0.6m),
            new RandomScenarioOptions { Runs = 2, Movement = RateMovement.Independent });

        // Only the inflation is a range, so every run draws once a year: 2 % and 6 % in the first year, then 6 %.
        var results = calculator.CalculatePeriods(1_000m, 3);

        results.Select(r => r.RandomRuns[0].Contribution.Nominal).ShouldBe([100m, 102m, 108.12m]);
        results.Select(r => r.RandomRuns[1].Contribution.Nominal).ShouldBe([100m, 106m, 112.36m]);
    }

    [Fact]
    public void In_every_random_run_each_contribution_follows_from_the_one_before()
    {
        const decimal increase = 0.02m;
        const decimal linkage = 0.6m;
        const int runs = 5;
        var calculator = new ScenarioPensionCalculator(
            new PensionOptions
            {
                AnnualInterestRate = Rate.Range(0.01m, 0.08m),
                AnnualInflationRate = Rate.Range(-0.01m, 0.06m),
                AccumulationYears = 10,
                PayoutYears = 5,
                Contribution = 2_400m,
                AnnualContributionIncrease = increase,
                ContributionInflationLinkage = linkage,
            },
            new SystemRandomSource(seed: 15),
            new RandomScenarioOptions { Runs = runs });

        var results = calculator.CalculatePeriods(10_000m, 15);

        for (var run = 0; run < runs; run++)
        {
            var path = results.Select(result => result.RandomRuns[run]).ToArray();
            path[0].Contribution.Nominal.ShouldBe(2_400m);
            for (var year = 1; year < 10; year++)
            {
                path[year].Contribution.Nominal.ShouldBeApproximately(
                    path[year - 1].Contribution.Nominal * (1m + increase) * (1m + linkage * path[year - 1].InflationRate));
            }

            path.Skip(10).ShouldAllBe(result => result.Contribution.Nominal == 0m);
        }
    }

    [Theory]
    [MemberData(nameof(OrderingRuns))]
    public void With_linked_contributions_the_real_order_of_the_scenarios_holds(decimal linkage, int payoutYears)
    {
        var options = new PensionOptions
        {
            AnnualInterestRate = Rate.Range(0.01m, 0.08m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
            AccumulationYears = 10,
            PayoutYears = payoutYears,
            Contribution = 2_400m,
            ContributionInflationLinkage = linkage,
        };

        foreach (var result in Pensions.Scenarios(options).CalculatePeriods(10_000m, 10 + payoutYears))
        {
            ShouldBeOrdered(result, r => r.Contribution.Real);
            ShouldBeOrdered(result, r => r.ClosingBalance.Real);
            ShouldBeOrdered(result, r => r.Payout.Real);
            ShouldBeOrdered(result, r => r.TotalPayouts.Real);
            ShouldBeOrdered(result, r => r.TotalInterest.Real);
        }
    }

    [Fact]
    public void The_highest_inflation_raises_linked_contributions_the_most_so_the_nominal_order_can_flip()
    {
        var options = new PensionOptions
        {
            AnnualInterestRate = Rate.Range(0.03m, 0.04m),
            AnnualInflationRate = Rate.Range(0m, 0.1m),
            AccumulationYears = 20,
            PayoutYears = 1,
            Contribution = 1_000m,
            ContributionInflationLinkage = 1m,
        };

        var result = Pensions.Scenarios(options).CalculateFinal(0m, 20);

        result.Minimum.Contribution.Nominal.ShouldBeGreaterThan(result.Maximum.Contribution.Nominal);
        result.Minimum.ClosingBalance.Nominal.ShouldBeGreaterThan(result.Maximum.ClosingBalance.Nominal);
        result.Minimum.ClosingBalance.Real.ShouldBeLessThan(result.Maximum.ClosingBalance.Real);
    }

    /// <summary>
    /// A pension that contributes <paramref name="contribution"/> linked to inflation: three accumulation years, one
    /// payout year and no return unless set.
    /// </summary>
    private static PensionCalculator Linked(
        decimal linkage,
        decimal? annualInflationRate = null,
        int accumulationYears = 3,
        int payoutYears = 1,
        decimal contribution = 100m,
        decimal annualContributionIncrease = 0m,
        decimal annualInterestRate = 0m) =>
        Pensions.Calculator(
            annualInterestRate,
            accumulationYears,
            payoutYears,
            contribution,
            annualContributionIncrease,
            annualInflationRate,
            linkage);

    /// <summary>A partly linked, rising contribution with a return and inflation, for the consistency checks.</summary>
    private static PensionCalculator Consistent() =>
        Linked(
            0.7m,
            annualInflationRate: 0.03m,
            accumulationYears: 15,
            payoutYears: 10,
            contribution: 2_400m,
            annualContributionIncrease: 0.01m,
            annualInterestRate: 0.05m);

    /// <summary>One input per year, each with its own inflation.</summary>
    private static PeriodInput[] Inflation(params decimal[] rates) =>
        [.. rates.Select(rate => new PeriodInput { InflationRate = Rate.Fixed(rate) })];

    private static void ShouldBeOrdered(
        ScenarioResult<PensionPeriodResult> result,
        Func<PensionPeriodResult, decimal> figure)
    {
        figure(result.Minimum).ShouldBeLessThanOrEqualTo(figure(result.Average));
        figure(result.Average).ShouldBeLessThanOrEqualTo(figure(result.Maximum));
    }
}
