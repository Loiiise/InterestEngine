namespace InterestEngine.Loan.Tests;

// The random scenario runs once, on a StubRandomSource, so every expectation is deterministic. For a loan the maximum
// scenario, with the highest interest, is the most expensive one.
public class ScenarioTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new ScenarioLoanCalculator(null!));

    [Theory]
    [MemberData(nameof(Periods))]
    public void Period_comes_from_the_options(Period period) =>
        Loans.Scenarios(Rate.Range(0.01m, 0.02m), period: period).Period.ShouldBe(period);

    [Fact]
    public void Each_scenario_picks_its_own_annual_rates()
    {
        var result = Loans.Scenarios(Rate.Range(0.03m, 0.07m), Rate.Range(0.01m, 0.04m)).CalculateFinal(1_000m, 1);

        AssertRates(result.Minimum, interestRate: 0.03m, inflationRate: 0.04m);
        AssertRates(result.Maximum, interestRate: 0.07m, inflationRate: 0.01m);
        AssertRates(result.Average, interestRate: 0.05m, inflationRate: 0.025m);
        AssertRates(result.Random, interestRate: 0.04m, inflationRate: 0.0175m);
        result.Average.Interest.Nominal.ShouldBe(50m);
    }

    [Fact]
    public void The_maximum_scenario_charges_the_most_interest()
    {
        var result = Loans.Scenarios(Rate.Range(0.02m, 0.08m)).CalculateFinal(10_000m, 10);

        result.Maximum.TotalInterest.Nominal.ShouldBeGreaterThan(result.Average.TotalInterest.Nominal);
        result.Average.TotalInterest.Nominal.ShouldBeGreaterThan(result.Minimum.TotalInterest.Nominal);
        result.Maximum.TotalPayments.Nominal.ShouldBeGreaterThan(result.Minimum.TotalPayments.Nominal);
    }

    [Fact]
    public void Every_scenario_pays_off_the_loan_in_its_term()
    {
        var result = Loans.Scenarios(Rate.Range(0.02m, 0.08m), Rate.Range(0m, 0.04m)).CalculateFinal(10_000m, 10);

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].ClosingBalance.Nominal.ShouldBe(0m);
            result[scenario].TotalRepayments.Nominal.ShouldBeApproximately(10_000m);
        }
    }

    [Fact]
    public void Every_scenario_keeps_a_fixed_payment()
    {
        var result = Loans.Scenarios(
                Rate.Range(0.02m, 0.08m),
                repaymentType: LoanRepaymentType.FixedPayment,
                termInPeriods: null,
                payment: 1_000m)
            .CalculateFinal(5_000m, 1);

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Payment.Nominal.ShouldBe(1_000m);
        }

        result.Minimum.ClosingBalance.Nominal.ShouldBe(4_100m);
        result.Maximum.ClosingBalance.Nominal.ShouldBe(4_400m);
    }

    [Fact]
    public void Seeded_random_runs_can_be_reproduced()
    {
        var options = new LoanOptions
        {
            Period = Period.Month,
            AnnualInterestRate = Rate.Range(0.03m, 0.09m),
            AnnualInflationRate = Rate.Range(0m, 0.04m),
            TermInPeriods = 60,
        };
        var randomOptions = new RandomScenarioOptions { Runs = 20 };

        var first = new ScenarioLoanCalculator(options, new SystemRandomSource(42), randomOptions)
            .CalculatePeriods(15_000m, 60);
        var second = new ScenarioLoanCalculator(options, new SystemRandomSource(42), randomOptions)
            .CalculatePeriods(15_000m, 60);

        second.ShouldBe(first);
        first[^1].RandomRuns.Select(run => run.ClosingBalance.Nominal).ShouldAllBe(debt => debt == 0m);
    }

    [Fact]
    public void An_adjustment_reaches_every_scenario()
    {
        var simulation = Loans.Scenarios(Rate.Range(0.02m, 0.08m)).StartSimulation(10_000m);

        simulation.Adjust(-1_000m);
        var result = simulation.Next();

        foreach (var scenario in Enum.GetValues<Scenario>())
        {
            result[scenario].Adjustment.Nominal.ShouldBe(-1_000m - result[scenario].Payment.Nominal);
        }
    }

    private static void AssertRates(LoanPeriodResult result, decimal interestRate, decimal inflationRate)
    {
        result.InterestRate.ShouldBe(interestRate);
        result.InflationRate.ShouldBe(inflationRate);
    }
}
