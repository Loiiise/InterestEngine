namespace InterestEngine.Plan.Tests;

// The plan picks the rates of every month once, from one rate path per calculation: the inflation, and a position from 0
// to 1 at which it places the rate range of every account. The recording selector picks the lowest interest rate and the
// highest inflation, so its position is 0.
public class MarketTests
{
    [Fact]
    public void Starts_one_monthly_rate_path_per_calculation()
    {
        var selector = new RecordingRateSelector();
        var calculator = new PlanCalculator(Options(Rate.Range(0.02m, 0.08m)), selector);

        calculator.CalculatePeriods(1_000m, 3);
        calculator.CalculatePeriods(1_000m, 3);

        selector.StartedPaths.ShouldBe([Period.Month, Period.Month]);
    }

    [Fact]
    public void Asks_the_path_once_a_month_for_a_position_and_the_inflation()
    {
        var selector = new RecordingRateSelector();
        var inflation = Rate.Range(0.01m, 0.03m);

        new PlanCalculator(Options(Rate.Range(0.02m, 0.08m)) with { AnnualInflationRate = inflation }, selector)
            .CalculatePeriods(1_000m, 3);

        var request = (1, Rate.Range(0m, 1m), inflation);
        selector.Requests.ShouldBe([request, request, request]);
    }

    [Fact]
    public void Asks_for_a_fixed_position_when_no_rate_is_a_range()
    {
        var selector = new RecordingRateSelector();

        new PlanCalculator(Options(Rate.Fixed(0.05m)) with { AnnualInflationRate = Rate.Fixed(0.02m) }, selector)
            .CalculatePeriods(1_000m, 1);

        selector.Requests.ShouldBe([(1, Rate.Fixed(0m), Rate.Fixed(0.02m))]);
    }

    [Fact]
    public void Without_inflation_asks_for_0_percent()
    {
        var selector = new RecordingRateSelector();

        new PlanCalculator(Options(Rate.Fixed(0.05m)), selector).CalculatePeriods(1_000m, 1);

        selector.Requests.ShouldBe([(1, Rate.Fixed(0m), Rate.Fixed(0m))]);
    }

    [Fact]
    public void A_ranged_cash_rate_asks_for_a_position()
    {
        var selector = new RecordingRateSelector();
        var options = new PlanOptions { Cash = new CashOptions { AnnualInterestRate = Rate.Range(0m, 0.02m) } };

        new PlanCalculator(options, selector).CalculatePeriods(1_000m, 1);

        selector.Requests.ShouldBe([(1, Rate.Range(0m, 1m), Rate.Fixed(0m))]);
    }

    [Fact]
    public void Asks_for_the_inflation_passed_in_instead()
    {
        var selector = new RecordingRateSelector();

        new PlanCalculator(Options(Rate.Fixed(0.05m)) with { AnnualInflationRate = Rate.Range(0.01m, 0.03m) }, selector)
            .CalculatePeriods(1_000m, [new PeriodInput { InflationRate = Rate.Fixed(0.04m) }]);

        selector.Requests.ShouldBe([(1, Rate.Fixed(0m), Rate.Fixed(0.04m))]);
    }

    [Fact]
    public void A_cash_rate_passed_in_as_a_range_asks_for_a_position()
    {
        var selector = new RecordingRateSelector();

        new PlanCalculator(Options(Rate.Fixed(0.05m)), selector)
            .CalculatePeriods(1_000m, [new PeriodInput { InterestRate = Rate.Range(0m, 0.02m) }]);

        selector.Requests.ShouldBe([(1, Rate.Range(0m, 1m), Rate.Fixed(0m))]);
    }

    [Fact]
    public void Every_rate_range_is_placed_at_the_position()
    {
        var first = Plans.Pot("A", Rate.Range(0.02m, 0.10m), 1_000m);
        var second = Plans.Pot("B", Rate.Range(-0.04m, 0.12m), 1_000m);
        var fourOnePercents = 4m * Plans.OnePercentAMonth;
        var options = new PlanOptions
        {
            AnnualInflationRate = Rate.Range(0m, fourOnePercents),
            Cash = new CashOptions { AnnualInterestRate = Rate.Range(0m, fourOnePercents) },
            Accounts = [first, second],
        };
        var selector = new ScenarioRateSelector(Scenario.Random, new StubRandomSource(0.25m), RateMovement.Independent);

        var result = new PlanCalculator(options, selector).CalculateFinal(1_000m, 1);

        result.Cash.InterestRate.ShouldBe(0.01m);
        result.Of(first).ShouldNotBeNull().InterestRate.ShouldBe(Plans.Monthly(0.04m));
        result.Of(second).ShouldNotBeNull().InterestRate.ShouldBe(0m);
        result.InflationRate.ShouldBe(0.01m);
    }

    [Fact]
    public void Every_pot_turns_its_annual_rate_into_a_monthly_one_its_own_way()
    {
        var nominal = Plans.Pot("Nominaal", 0.12m, 1_000m);
        nominal = nominal with { Options = nominal.Options with { InterestRateConvention = AnnualRateConvention.Nominal } };
        var effective = Plans.Pot("Effectief", 0.12m, 1_000m);

        var result = new PlanCalculator(new PlanOptions { Accounts = [nominal, effective] }).CalculateFinal(0m, 1);

        result.Of(nominal).ShouldNotBeNull().InterestRate.ShouldBe(0.01m);
        result.Of(effective).ShouldNotBeNull().InterestRate.ShouldBe(Plans.Monthly(0.12m));
    }

    [Fact]
    public void A_cash_rate_passed_in_replaces_the_rate_of_cash_alone()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);

        var result = new PlanCalculator(new PlanOptions { Accounts = [savings] })
            .CalculateFinal(1_000m, [new PeriodInput { InterestRate = Rate.Fixed(Plans.OnePercentAMonth) }]);

        result.Cash.Interest.Nominal.ShouldBe(10m);
        result.Accounts[savings].Interest.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void The_inflation_passed_in_replaces_that_of_every_account()
    {
        var savings = Plans.Pot("Sparen", startingBalance: 1_000m);

        var result = new PlanCalculator(new PlanOptions { Accounts = [savings] })
            .CalculateFinal(1_000m, [new PeriodInput { InflationRate = Plans.InflationOfOnePercent }]);

        result.InflationRate.ShouldBe(0.01m);
        result.Cash.InflationRate.ShouldBe(0.01m);
        result.Of(savings).ShouldNotBeNull().InflationRate.ShouldBe(0.01m);
    }

    [Fact]
    public void A_rate_the_path_rejects_leaves_the_simulation_as_it_was()
    {
        var calculator = new PlanCalculator(new PlanOptions { CashFlow = Plans.Income(500m) });
        var simulation = calculator.StartSimulation(1_000m);
        simulation.Adjust(200m);

        Should.Throw<ArgumentException>(() =>
            simulation.Next(new PeriodInput { InflationRate = Rate.Range(0.01m, 0.02m) }));

        simulation.PeriodsCompleted.ShouldBe(0);
        simulation.Next().ClosingBalance.Nominal.ShouldBe(1_700m);
    }

    private static PlanOptions Options(Rate potRate) =>
        new() { Accounts = [Plans.Pot("Beleggen", potRate, 1_000m)] };
}
