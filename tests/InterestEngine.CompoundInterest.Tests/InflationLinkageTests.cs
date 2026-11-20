namespace InterestEngine.CompoundInterest.Tests;

// At the start of every year after the first, a linked contribution is last year's times 1 + the annual increase and
// times 1 + the linkage × the inflation of the year before. 10 % inflation on round numbers keeps the hand-checked
// values exact. A monthly calculation turns annual inflation into a monthly rate with a root, so its twelve months only
// come close to the annual rate, and its contributions are compared approximately.
public class InflationLinkageTests
{
    public static TheoryData<decimal> LinkagesFromZeroToOne => [0m, 0.5m, 1m];

    public static TheoryData<decimal> LinkagesOutsideZeroToOne =>
        [-0.0001m, 1.0001m, -1m, 2m, decimal.MinValue, decimal.MaxValue];

    public static TheoryData<decimal> Increases => [0m, 0.03m, -0.05m];

    public static TheoryData<ContributionTiming> Timings => [.. Enum.GetValues<ContributionTiming>()];

    public static TheoryData<Period, ContributionTiming> PeriodsAndTimings =>
        Grid.Of(Enum.GetValues<Period>(), Enum.GetValues<ContributionTiming>());

    public static TheoryData<decimal, decimal> LinkagesAndIncreases => Grid.Of([0.5m, 1m], [0m, 0.03m]);

    public static TheoryData<decimal, decimal, decimal, ContributionTiming> GrowingAnnuities => Grid.Of(
        [0m, 0.03m, 0.07m],
        [0.02m, -0.01m],
        [0.5m, 1m],
        Enum.GetValues<ContributionTiming>());

    public static TheoryData<int, ContributionTiming> MonthlyRuns => Grid.Of(
        [1, 12, 13, 60, 121],
        Enum.GetValues<ContributionTiming>());

    public static TheoryData<decimal, ContributionTiming, Period> OrderingRuns => Grid.Of(
        [0.5m, 1m],
        Enum.GetValues<ContributionTiming>(),
        Enum.GetValues<Period>());

    [Fact]
    public void The_linkage_is_0_unless_set() =>
        new CompoundInterestOptions { Period = Period.Year, AnnualInterestRate = Rate.Fixed(0.05m) }
            .ContributionInflationLinkage.ShouldBe(0m);

    [Theory]
    [MemberData(nameof(LinkagesFromZeroToOne))]
    public void A_linkage_from_0_to_1_is_accepted(decimal linkage) =>
        new CompoundInterestCalculator(Calculators.Options(0.05m, contributionInflationLinkage: linkage))
            .Options.ContributionInflationLinkage.ShouldBe(linkage);

    [Theory]
    [MemberData(nameof(LinkagesOutsideZeroToOne))]
    public void A_linkage_outside_0_to_1_is_rejected(decimal linkage) =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new CompoundInterestCalculator(Calculators.Options(0.05m, contributionInflationLinkage: linkage)));

    [Fact]
    public void The_scenario_calculator_checks_the_linkage_too() =>
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new ScenarioCompoundInterestCalculator(Calculators.Options(0.05m, contributionInflationLinkage: 1.5m)));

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
        Linked(1m).CalculatePeriods(0m, Inflation(0.1m, 0m, 0.2m, 0m))
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 110m, 110m, 132m]);

    [Fact]
    public void Deflation_lowers_a_linked_contribution() =>
        Linked(1m, annualInflationRate: -0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([100m, 90m, 81m]);

    [Fact]
    public void A_fully_linked_contribution_is_worth_the_same_at_the_start_of_every_year()
    {
        // The price index is 1, 1.1 and 1.21 at the start of the three years.
        var results = Linked(1m, annualInflationRate: 0.1m).CalculatePeriods(0m, 3);

        results.Select(r => r.Contribution).ShouldBe(
            [new Amount(100m, 100m), new Amount(110m, 100m), new Amount(121m, 100m)]);
        results[^1].TotalAdjustments.ShouldBe(new Amount(331m, 300m));
    }

    [Theory]
    [MemberData(nameof(Increases))]
    public void A_fully_linked_contribution_at_the_start_of_a_year_keeps_its_real_value(decimal increase)
    {
        var results = Linked(1m, annualContributionIncrease: increase)
            .CalculatePeriods(0m, Inflation(0.02m, 0.05m, -0.01m, 0.1m, 0.03m, 0m));

        for (var year = 0; year < results.Count; year++)
        {
            results[year].Contribution.Real.ShouldBeApproximately(100m * DecimalMath.Pow(1m + increase, year));
        }
    }

    [Fact]
    public void A_partly_linked_contribution_loses_real_value_more_slowly_than_an_unlinked_one()
    {
        var unlinked = Linked(0m, annualInflationRate: 0.05m).CalculatePeriods(0m, 10);
        var halfLinked = Linked(0.5m, annualInflationRate: 0.05m).CalculatePeriods(0m, 10);
        var fullyLinked = Linked(1m, annualInflationRate: 0.05m).CalculatePeriods(0m, 10);

        for (var year = 1; year < 10; year++)
        {
            unlinked[year].Contribution.Real.ShouldBeLessThan(halfLinked[year].Contribution.Real);
            halfLinked[year].Contribution.Real.ShouldBeLessThan(fullyLinked[year].Contribution.Real);
        }
    }

    [Fact]
    public void A_linked_monthly_contribution_only_rises_at_the_start_of_a_year()
    {
        var contributions = Linked(1m, annualInflationRate: 0.1m, period: Period.Month).CalculatePeriods(0m, 25)
            .Select(r => r.Contribution.Nominal).ToArray();

        contributions.Take(12).ShouldAllBe(contribution => contribution == 100m);
        contributions.Skip(12).Take(12).Distinct().Count().ShouldBe(1);
        contributions[12].ShouldBeApproximately(110m);
        contributions[24].ShouldBeApproximately(121m);
    }

    [Fact]
    public void Monthly_the_first_contribution_of_every_year_keeps_its_real_value()
    {
        var results = Linked(1m, annualInflationRate: 0.04m, period: Period.Month).CalculatePeriods(0m, 37);

        foreach (var month in new[] { 0, 12, 24, 36 })
        {
            results[month].Contribution.Real.ShouldBeApproximately(100m);
        }

        // Later in a year a contribution loses the inflation since the start of the year, until the next raise.
        results[11].Contribution.Real.ShouldBeLessThan(100m);
        results[23].Contribution.Real.ShouldBeLessThan(100m);
    }

    [Theory]
    [MemberData(nameof(LinkagesAndIncreases))]
    public void Monthly_and_yearly_calculators_raise_the_contribution_alike(decimal linkage, decimal increase)
    {
        // Every year has the same annual inflation in both calculations.
        decimal[] inflation = [0.02m, 0.06m, -0.01m, 0m, 0.03m];

        var yearly = Linked(linkage, annualContributionIncrease: increase).CalculatePeriods(0m, Inflation(inflation));
        var monthly = Linked(linkage, annualContributionIncrease: increase, period: Period.Month)
            .CalculatePeriods(0m, Inflation([.. inflation.SelectMany(rate => Enumerable.Repeat(rate, 12))]));

        for (var year = 0; year < inflation.Length; year++)
        {
            monthly[12 * year].Contribution.Nominal.ShouldBeApproximately(yearly[year].Contribution.Nominal);
        }
    }

    [Theory]
    [MemberData(nameof(Timings))]
    public void With_fixed_inflation_full_linkage_works_like_an_increase_equal_to_the_inflation(ContributionTiming timing)
    {
        var linked = Linked(1m, annualInflationRate: 0.02m, timing: timing, annualInterestRate: 0.05m)
            .CalculatePeriods(1_000m, 30);
        var increased = Linked(
                0m,
                annualInflationRate: 0.02m,
                annualContributionIncrease: 0.02m,
                timing: timing,
                annualInterestRate: 0.05m)
            .CalculatePeriods(1_000m, 30);

        for (var year = 0; year < 30; year++)
        {
            linked[year].Contribution.Nominal.ShouldBeApproximately(increased[year].Contribution.Nominal);
            linked[year].ClosingBalance.Nominal.ShouldBeApproximately(increased[year].ClosingBalance.Nominal);
        }
    }

    [Theory]
    [MemberData(nameof(GrowingAnnuities))]
    public void Linked_contributions_grow_like_a_growing_annuity(
        decimal rate,
        decimal inflation,
        decimal linkage,
        ContributionTiming timing)
    {
        var result = Linked(
                linkage,
                annualInflationRate: inflation,
                annualContributionIncrease: 0.01m,
                timing: timing,
                annualInterestRate: rate)
            .CalculateFinal(1_000m, 25);

        var growth = 1.01m * (1m + linkage * inflation) - 1m;
        var compounded = Oracle.Compound(1_000m, rate, 25);
        var contributions = CompoundInterestOracle.GrowingContributions(100m, growth, rate, 25, timing);
        result.ClosingBalance.Nominal.ShouldBeApproximately(
            compounded + contributions,
            Math.Abs(compounded) + Math.Abs(contributions));
    }

    [Theory]
    [MemberData(nameof(MonthlyRuns))]
    public void Linked_monthly_contributions_add_up_to_every_contribution_compounded_on_its_own(
        int months,
        ContributionTiming timing)
    {
        // 6 % a year, nominal, is exactly 0.5 % a month. Every twelve months the contribution rises by 3 % and by the 2 %
        // inflation of the year before.
        var result = Calculators.Calculator(
                0.06m,
                Period.Month,
                contribution: 100m,
                timing: timing,
                annualContributionIncrease: 0.03m,
                annualInflationRate: 0.02m,
                convention: AnnualRateConvention.Nominal,
                contributionInflationLinkage: 1m)
            .CalculateFinal(1_000m, months);

        var growth = Oracle.Compound(1_000m, 0.005m, months);
        var contributions = CompoundInterestOracle.EachContribution(
            period => 100m * DecimalMath.Pow(1.03m * 1.02m, (period - 1) / 12),
            0.005m,
            months,
            timing);
        result.ClosingBalance.Nominal.ShouldBeApproximately(growth + contributions);
    }

    [Fact]
    public void A_linked_withdrawal_takes_more_as_prices_rise() =>
        Linked(1m, annualInflationRate: 0.1m, contribution: -100m).CalculatePeriods(10_000m, 3)
            .Select(r => r.Contribution.Nominal).ShouldBe([-100m, -110m, -121m]);

    [Fact]
    public void A_linked_withdrawal_stops_at_the_balance_but_keeps_rising_as_planned()
    {
        var results = Linked(1m, annualInflationRate: 0.1m, contribution: -100m).CalculatePeriods(250m, 4);

        results.Select(r => r.PlannedContribution.Nominal).ShouldBe([-100m, -110m, -121m, -133.1m]);
        results.Select(r => r.Contribution.Nominal).ShouldBe([-100m, -110m, -40m, 0m]);
        results.Select(r => r.Shortfall.Nominal).ShouldBe([0m, 0m, 81m, 133.1m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([150m, 40m, 0m, 0m]);
    }

    [Fact]
    public void Without_a_linkage_the_planned_contribution_rises_by_the_increase_only() =>
        Linked(0m, annualInflationRate: 0.05m, annualContributionIncrease: 0.1m).CalculatePeriods(0m, 3)
            .Select(r => r.PlannedContribution.Nominal).ShouldBe([100m, 110m, 121m]);

    [Fact]
    public void The_planned_contribution_is_the_contribution_when_it_is_made_in_full()
    {
        var results = Calculators.Calculator(
                0.05m,
                Period.Month,
                contribution: 100m,
                annualContributionIncrease: 0.02m,
                annualInflationRate: 0.03m,
                contributionInflationLinkage: 0.5m)
            .CalculatePeriods(1_000m, 36);

        foreach (var result in results)
        {
            result.PlannedContribution.ShouldBe(result.Contribution);
        }
    }

    [Theory]
    [MemberData(nameof(Timings))]
    public void The_planned_contribution_is_the_contribution_minus_the_shortfall(ContributionTiming timing)
    {
        var results = Linked(
                0.5m,
                annualInflationRate: 0.04m,
                contribution: -150m,
                period: Period.Month,
                timing: timing,
                annualInterestRate: 0.03m)
            .CalculatePeriods(2_000m, 36);

        CompoundInterestPeriodResult? previous = null;
        foreach (var result in results)
        {
            var priceIndexWhenDue = timing == ContributionTiming.Start ? previous?.PriceIndex ?? 1m : result.PriceIndex;
            result.PlannedContribution.Nominal.ShouldBeApproximately(
                result.Contribution.Nominal - result.Shortfall.Nominal,
                150m);
            result.PlannedContribution.Real.ShouldBe(result.PlannedContribution.Nominal / priceIndexWhenDue);
            previous = result;
        }

        results[^1].Shortfall.Nominal.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public void Adjustments_passed_in_do_not_follow_inflation()
    {
        var simulation = Linked(1m, annualInflationRate: 0.1m).StartSimulation(0m);

        simulation.Next();
        simulation.Adjust(50m);
        var second = simulation.Next(new PeriodInput { AdjustmentAtEnd = 20m });
        var third = simulation.Next();

        second.Contribution.Nominal.ShouldBe(110m);
        second.Adjustment.Nominal.ShouldBe(180m);
        third.Contribution.Nominal.ShouldBe(121m);
        third.Adjustment.Nominal.ShouldBe(121m);
    }

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void Without_inflation_the_linkage_changes_nothing(Period period, ContributionTiming timing)
    {
        var linked = Linked(1m, annualContributionIncrease: 0.03m, period: period, timing: timing, annualInterestRate: 0.05m);
        var unlinked = Linked(0m, annualContributionIncrease: 0.03m, period: period, timing: timing, annualInterestRate: 0.05m);

        linked.CalculatePeriods(1_000m, 30).ShouldBe(unlinked.CalculatePeriods(1_000m, 30));
    }

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void CalculateFinal_equals_the_last_result_of_CalculatePeriods(Period period, ContributionTiming timing)
    {
        var calculator = Consistent(period, timing);

        calculator.CalculateFinal(1_000m, 40).ShouldBe(calculator.CalculatePeriods(1_000m, 40)[^1]);
    }

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void A_step_by_step_simulation_equals_CalculatePeriods(Period period, ContributionTiming timing)
    {
        var calculator = Consistent(period, timing);
        var simulation = calculator.StartSimulation(1_000m);

        for (var step = 0; step < 40; step++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(1_000m, 40));
    }

    [Fact]
    public void Each_scenario_raises_the_contribution_by_its_own_inflation()
    {
        var results = Calculators.Scenarios(
                Rate.Range(0m, 0.1m),
                Rate.Range(0m, 0.1m),
                contribution: 100m,
                contributionInflationLinkage: 1m)
            .CalculatePeriods(0m, 3);

        results.Select(r => r.Minimum.Contribution.Nominal).ShouldBe([100m, 110m, 121m]);
        results.Select(r => r.Maximum.Contribution.Nominal).ShouldBe([100m, 100m, 100m]);
        results.Select(r => r.Average.Contribution.Nominal).ShouldBe([100m, 105m, 110.25m]);
        results.Select(r => r.Random.Contribution.Nominal).ShouldBe([100m, 102.5m, 105.0625m]);
    }

    [Fact]
    public void Every_random_run_raises_the_contribution_by_its_own_inflation()
    {
        var calculator = new ScenarioCompoundInterestCalculator(
            Calculators.Options(0.05m, contribution: 100m, contributionInflationLinkage: 1m) with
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

    [Theory]
    [MemberData(nameof(PeriodsAndTimings))]
    public void In_every_random_run_each_planned_contribution_follows_from_the_one_before(
        Period period,
        ContributionTiming timing)
    {
        const decimal increase = 0.02m;
        const decimal linkage = 0.6m;
        const int runs = 5;
        var calculator = new ScenarioCompoundInterestCalculator(
            new CompoundInterestOptions
            {
                Period = period,
                AnnualInterestRate = Rate.Range(0m, 0.08m),
                AnnualInflationRate = Rate.Range(-0.01m, 0.06m),
                Contribution = 100m,
                ContributionTiming = timing,
                AnnualContributionIncrease = increase,
                ContributionInflationLinkage = linkage,
            },
            new SystemRandomSource(seed: 15),
            new RandomScenarioOptions { Runs = runs });
        var periodsPerYear = period.PeriodsPerYear();

        var results = calculator.CalculatePeriods(1_000m, 4 * periodsPerYear);

        for (var run = 0; run < runs; run++)
        {
            var path = results.Select(result => result.RandomRuns[run]).ToArray();
            path[0].PlannedContribution.Nominal.ShouldBe(100m);
            for (var index = 1; index < path.Length; index++)
            {
                var planned = path[index - 1].PlannedContribution.Nominal;
                if (index % periodsPerYear == 0)
                {
                    // The price index at the start of this year, and at the start of the year before.
                    var yearStart = path[index - 1].PriceIndex;
                    var previousYearStart = index == periodsPerYear ? 1m : path[index - 1 - periodsPerYear].PriceIndex;
                    planned *= (1m + increase) * (1m + linkage * (yearStart / previousYearStart - 1m));
                }

                path[index].PlannedContribution.Nominal.ShouldBeApproximately(planned);
            }
        }
    }

    [Theory]
    [MemberData(nameof(OrderingRuns))]
    public void With_linked_contributions_the_real_order_of_the_scenarios_holds(
        decimal linkage,
        ContributionTiming timing,
        Period period)
    {
        var calculator = Calculators.Scenarios(
            Rate.Range(-0.01m, 0.08m),
            Rate.Range(0m, 0.04m),
            period,
            contribution: 100m,
            timing: timing,
            contributionInflationLinkage: linkage);

        foreach (var result in calculator.CalculatePeriods(1_000m, 40))
        {
            result.Minimum.ClosingBalance.Real.ShouldBeLessThanOrEqualTo(result.Average.ClosingBalance.Real);
            result.Average.ClosingBalance.Real.ShouldBeLessThanOrEqualTo(result.Maximum.ClosingBalance.Real);
        }
    }

    [Fact]
    public void The_highest_inflation_raises_linked_contributions_the_most_so_the_nominal_order_can_flip()
    {
        var result = Calculators.Scenarios(
                Rate.Range(0.03m, 0.04m),
                Rate.Range(0m, 0.1m),
                contribution: 1_000m,
                contributionInflationLinkage: 1m)
            .CalculateFinal(0m, 20);

        result.Minimum.Contribution.Nominal.ShouldBeGreaterThan(result.Maximum.Contribution.Nominal);
        result.Minimum.ClosingBalance.Nominal.ShouldBeGreaterThan(result.Maximum.ClosingBalance.Nominal);
        result.Minimum.ClosingBalance.Real.ShouldBeLessThan(result.Maximum.ClosingBalance.Real);
    }

    /// <summary>
    /// A calculator that contributes <paramref name="contribution"/> linked to inflation: yearly, at the start of the
    /// year and without interest unless set.
    /// </summary>
    private static CompoundInterestCalculator Linked(
        decimal linkage,
        decimal? annualInflationRate = null,
        decimal contribution = 100m,
        decimal annualContributionIncrease = 0m,
        Period period = Period.Year,
        ContributionTiming timing = ContributionTiming.Start,
        decimal annualInterestRate = 0m) =>
        Calculators.Calculator(
            annualInterestRate,
            period,
            contribution,
            timing,
            annualContributionIncrease,
            annualInflationRate,
            contributionInflationLinkage: linkage);

    /// <summary>A partly linked, rising contribution with interest and inflation, for the consistency checks.</summary>
    private static CompoundInterestCalculator Consistent(Period period, ContributionTiming timing) =>
        Linked(
            0.7m,
            annualInflationRate: 0.03m,
            contribution: 150m,
            annualContributionIncrease: 0.01m,
            period: period,
            timing: timing,
            annualInterestRate: 0.04m);

    /// <summary>One input per period, each with its own annual inflation.</summary>
    private static PeriodInput[] Inflation(params decimal[] rates) =>
        [.. rates.Select(rate => new PeriodInput { InflationRate = Rate.Fixed(rate) })];
}
