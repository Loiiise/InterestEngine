namespace InterestEngine.Mortgage.Tests;

// The random scenario runs once, on a StubRandomSource, so every expectation is deterministic. Every month the random
// path draws the follow-up rate first and then the inflation, but only for a rate that is a range.
public class ScenarioTests
{
    public static TheoryData<MortgageRepaymentType, int> OrderingRuns => Grid.Of(
        Enum.GetValues<MortgageRepaymentType>(),
        [1, 12, 60]);

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new ScenarioMortgageCalculator(null!));

    [Fact]
    public void Period_is_a_month() =>
        Mortgages.Scenarios(RangedOptions()).Period.ShouldBe(Period.Month);

    [Fact]
    public void Every_scenario_pays_the_agreed_rate_during_the_first_fixed_rate_period()
    {
        foreach (var result in Mortgages.Scenarios(RangedOptions()).CalculatePeriods(1_200m, 6))
        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].InterestRate.ShouldBe(0.01m);
        }
    }

    [Fact]
    public void Each_scenario_picks_its_own_follow_up_rate()
    {
        foreach (var result in Mortgages.Scenarios(RangedOptions()).CalculatePeriods(1_200m, 12).Skip(6))
        {
            result.Minimum.InterestRate.ShouldBe(0.005m);
            result.Maximum.InterestRate.ShouldBe(0.015m);
            result.Average.InterestRate.ShouldBe(0.01m);
            result.Random.InterestRate.ShouldBe(0.0075m);
        }
    }

    [Fact]
    public void Each_scenario_picks_its_own_inflation()
    {
        var result = Mortgages.Scenarios(RangedOptions()).CalculateFinal(1_200m, 12);

        result.Minimum.PriceIndex.ShouldBeApproximately(1.03m);
        result.Maximum.PriceIndex.ShouldBeApproximately(1.01m);
        result.Average.PriceIndex.ShouldBeApproximately(1.02m);
        result.Random.PriceIndex.ShouldBeApproximately(1.015m);
    }

    [Theory]
    [MemberData(nameof(OrderingRuns))]
    public void The_minimum_is_the_cheapest_and_the_maximum_the_most_expensive(
        MortgageRepaymentType repaymentType,
        int fixedRatePeriod)
    {
        var options = new MortgageOptions
        {
            RepaymentType = repaymentType,
            AnnualInterestRate = 0.04m,
            TermInMonths = 120,
            FixedRatePeriodInMonths = fixedRatePeriod,
            FollowUpAnnualInterestRate = Rate.Range(0.01m, 0.08m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
        };

        foreach (var result in Mortgages.Scenarios(options).CalculatePeriods(200_000m, 120))
        {
            ShouldBeOrdered(result, r => r.TotalInterest.Nominal);
            ShouldBeOrdered(result, r => r.TotalInterest.Real);
            ShouldBeOrdered(result, r => r.TotalPayments.Nominal);
            ShouldBeOrdered(result, r => r.TotalPayments.Real);
        }
    }

    [Fact]
    public void A_random_rate_holds_for_the_whole_fixed_rate_period()
    {
        var options = new MortgageOptions
        {
            RepaymentType = MortgageRepaymentType.Linear,
            AnnualInterestRate = 0.06m,
            TermInMonths = 12,
            FixedRatePeriodInMonths = 3,
            FollowUpAnnualInterestRate = Rate.Range(0.12m, 0.24m),
        };

        // One draw a month, for the follow-up rate; only the draws of months 4, 7 and 10 fix a rate.
        var results = Mortgages.Scenarios(options, 0.1m, 0.2m, 0.3m, 0.4m, 0.5m, 0.6m, 0.7m, 0.8m, 0.9m, 0m, 0.25m, 0.75m)
            .CalculatePeriods(1_200m, 12);

        results.Select(r => r.Random.InterestRate)
            .ShouldBe([0.005m, 0.005m, 0.005m, 0.014m, 0.014m, 0.014m, 0.017m, 0.017m, 0.017m, 0.01m, 0.01m, 0.01m]);
    }

    [Fact]
    public void Random_inflation_moves_every_month_while_the_rate_stays_fixed()
    {
        var options = new MortgageOptions
        {
            RepaymentType = MortgageRepaymentType.Annuity,
            AnnualInterestRate = 0.06m,
            TermInMonths = 3,
            FollowUpAnnualInterestRate = Rate.Range(0.12m, 0.24m),
            AnnualInflationRate = Rate.Range(0m, 0.12m),
        };

        // Two draws a month: the follow-up rate, then the inflation.
        var results = Mortgages.Scenarios(options, 0.9m, 0m, 0.9m, 0.5m, 0.9m, 0.25m).CalculatePeriods(1_000m, 3);

        results.Select(r => r.Random.InterestRate).ShouldAllBe(rate => rate == 0.005m);
        Mortgages.AnnualInflation(results[0].Random).ShouldBeApproximately(0m);
        Mortgages.AnnualInflation(results[1].Random).ShouldBeApproximately(0.06m);
        Mortgages.AnnualInflation(results[2].Random).ShouldBeApproximately(0.03m);
    }

    [Fact]
    public void Fixed_rates_give_four_identical_scenarios()
    {
        var calculator = new ScenarioMortgageCalculator(
            Mortgages.Options(
                MortgageRepaymentType.Annuity,
                0.04m,
                termInMonths: 48,
                fixedRatePeriodInMonths: 12,
                followUpAnnualInterestRate: 0.05m,
                annualInflationRate: 0.02m,
                additionalParts: [Mortgages.Part(20_000m, MortgageRepaymentType.InterestOnly, 0.045m, termInMonths: 24)]),
            new StubRandomSource(0.6m),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });

        foreach (var result in calculator.CalculatePeriods(100_000m, 48))
        {
            result.Maximum.ShouldBe(result.Minimum);
            result.Average.ShouldBe(result.Minimum);
            result.Random.ShouldBe(result.Minimum);
        }
    }

    [Fact]
    public void Calculates_the_random_scenario_once_per_run()
    {
        var calculator = new ScenarioMortgageCalculator(
            RangedOptions(),
            new SystemRandomSource(seed: 7),
            new RandomScenarioOptions { Runs = 3 });

        calculator.CalculateFinal(1_200m, 12).RandomRuns.Count.ShouldBe(3);
    }

    [Fact]
    public void Every_random_run_shares_its_inflation_over_the_parts()
    {
        var options = RangedOptions() with
        {
            AdditionalParts =
            [
                Mortgages.Part(600m, MortgageRepaymentType.Annuity, 0.24m, termInMonths: 12, fixedRatePeriodInMonths: 2),
            ],
        };
        var calculator = new ScenarioMortgageCalculator(
            options,
            new SystemRandomSource(seed: 11),
            new RandomScenarioOptions { Runs = 5 });

        foreach (var result in calculator.CalculatePeriods(1_800m, 12))
        foreach (var run in result.RandomRuns)
        {
            run.Parts[0].InflationRate.ShouldBe(run.Parts[1].InflationRate);
            run.Parts[0].PriceIndex.ShouldBe(run.Parts[1].PriceIndex);
        }
    }

    [Fact]
    public void Extra_repayments_apply_to_every_scenario()
    {
        var simulation = Mortgages.Scenarios(RangedOptions() with { RepaymentType = MortgageRepaymentType.Linear })
            .StartSimulation(1_200m);

        simulation.Adjust(-600m);
        var result = simulation.Next();

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Repayment.Nominal.ShouldBe(50m);
            result[scenario].ClosingBalance.Nominal.ShouldBe(550m);
        }
    }

    private static void ShouldBeOrdered(
        ScenarioResult<MortgagePeriodResult> result,
        Func<MortgagePeriodResult, decimal> figure)
    {
        figure(result.Minimum).ShouldBeLessThanOrEqualTo(figure(result.Average));
        figure(result.Average).ShouldBeLessThanOrEqualTo(figure(result.Maximum));
    }

    /// <summary>
    /// Interest-only at 1 % a month, fixed for 6 months, then 0.5-1.5 % a month; 1-3 % inflation a year.
    /// </summary>
    private static MortgageOptions RangedOptions() =>
        new()
        {
            RepaymentType = MortgageRepaymentType.InterestOnly,
            AnnualInterestRate = 0.12m,
            TermInMonths = 12,
            FixedRatePeriodInMonths = 6,
            FollowUpAnnualInterestRate = Rate.Range(0.06m, 0.18m),
            AnnualInflationRate = Rate.Range(0.01m, 0.03m),
        };
}
