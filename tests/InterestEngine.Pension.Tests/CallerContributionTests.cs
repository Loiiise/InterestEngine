namespace InterestEngine.Pension.Tests;

// A calculation can take the contribution of every accumulation year from its caller, as a plan does. The return is 5 %
// and nothing follows inflation unless a test says otherwise.
public class CallerContributionTests
{
    [Fact]
    public void Requires_contributions() =>
        Should.Throw<ArgumentNullException>(() => Calculator().StartSimulation(0m, null!));

    [Fact]
    public void Rejects_a_negative_starting_amount() =>
        Should.Throw<ArgumentOutOfRangeException>(() => Calculator().StartSimulation(-1m, _ => 0m));

    [Fact]
    public void Asks_for_the_contribution_of_every_accumulation_year_once()
    {
        List<int> asked = [];

        Calculator().StartSimulation(0m, year =>
            {
                asked.Add(year);
                return 1_000m;
            })
            .Run(5);

        asked.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public void Every_accumulation_year_contributes_what_the_caller_gives()
    {
        var results = Calculator().StartSimulation(0m, year => 1_000m * year).Run(3);

        results.Select(result => result.Contribution.Nominal).ShouldBe([1_000m, 2_000m, 3_000m]);
        results.Select(result => result.ClosingBalance.Nominal).ShouldBe([1_050m, 3_202.5m, 6_512.625m]);
    }

    [Fact]
    public void The_contribution_the_options_plan_is_ignored()
    {
        var calculator = new PensionCalculator(
            Pensions.Options(0.05m, accumulationYears: 3, payoutYears: 2, contribution: 500m, annualContributionIncrease: 0.1m));

        calculator.StartSimulation(0m, _ => 1_000m).Run(2)
            .Select(result => result.Contribution.Nominal).ShouldBe([1_000m, 1_000m]);
    }

    [Fact]
    public void The_contributions_the_options_plan_give_the_same_calculation_when_the_caller_gives_them()
    {
        var calculator = new PensionCalculator(
            Pensions.Options(
                0.05m,
                accumulationYears: 3,
                payoutYears: 2,
                contribution: 1_000m,
                annualContributionIncrease: 0.02m,
                annualInflationRate: 0.03m));

        calculator.StartSimulation(10_000m, year => 1_000m * DecimalMath.Pow(1.02m, year - 1)).Run(6)
            .ShouldBe(calculator.CalculatePeriods(10_000m, 6));
    }

    [Fact]
    public void A_contribution_from_the_caller_is_taxed_like_a_planned_one()
    {
        var options = Pensions.Options(0.05m, accumulationYears: 3, payoutYears: 2, contribution: 1_000m)
            .TaxedWith(Taxes.Flat(0.4m));
        var calculator = new PensionCalculator(options);

        var results = calculator.StartSimulation(0m, _ => 1_000m).Run(5);

        results.ShouldBe(calculator.CalculatePeriods(0m, 5));
        results[0].TaxRefund.Nominal.ShouldBe(400m);
        results[0].Alternative.Contribution.Nominal.ShouldBe(600m);
    }

    [Fact]
    public void A_negative_contribution_is_rejected_and_leaves_the_simulation_as_it_was()
    {
        var selector = new RecordingRateSelector();
        var simulation = new PensionCalculator(Pensions.Options(0.05m, accumulationYears: 3, payoutYears: 2), selector)
            .StartSimulation(0m, _ => -1m);

        Should.Throw<ArgumentOutOfRangeException>(() => simulation.Next());

        simulation.PeriodsCompleted.ShouldBe(0);
        selector.Requests.ShouldBeEmpty();
    }

    [Fact]
    public void Simulations_with_contributions_from_the_caller_are_independent()
    {
        var calculator = Calculator();
        var first = calculator.StartSimulation(0m, _ => 1_000m);
        var second = calculator.StartSimulation(0m, _ => 2_000m);

        first.Next();
        var result = second.Next();

        result.Contribution.Nominal.ShouldBe(2_000m);
        first.Results[0].Contribution.Nominal.ShouldBe(1_000m);
    }

    private static PensionCalculator Calculator() =>
        new(Pensions.Options(0.05m, accumulationYears: 3, payoutYears: 2));
}
