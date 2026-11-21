namespace InterestEngine.Loan.Tests;

// A variable rate: every period picks its annual rate, from the options, a rate passed in, or a range through a rate
// selector. The recording selector picks the lowest interest rate and the highest inflation.
public class VariableRateTests
{
    [Fact]
    public void A_rate_passed_in_replaces_the_annual_rate_of_its_period()
    {
        var results = Loans.Yearly(LoanRepaymentType.Annuity, 0.1m, termInPeriods: 3).CalculatePeriods(
            1_000m,
            [new PeriodInput(), new PeriodInput { InterestRate = Rate.Fixed(0.2m) }, new PeriodInput()]);

        results.Select(r => r.InterestRate).ShouldBe([0.1m, 0.2m, 0.1m]);
    }

    [Fact]
    public void A_new_rate_recalculates_the_annuity_and_keeps_the_end_of_the_term()
    {
        // 1 % a month for a year, then 2 %.
        var inputs = Enumerable.Range(1, 24)
            .Select(month => new PeriodInput { InterestRate = month > 12 ? Rate.Fixed(0.24m) : null })
            .ToList();

        var results = Loans.Monthly(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 24).CalculatePeriods(12_000m, inputs);

        var first = Oracle.AnnuityPayment(12_000m, 0.01m, 24);
        var second = Oracle.AnnuityPayment(LoanOracle.AnnuityDebt(12_000m, 0.01m, 24, 12), 0.02m, 12);
        foreach (var result in results.Take(12))
        {
            result.Payment.Nominal.ShouldBeApproximately(first);
        }

        foreach (var result in results.Skip(12))
        {
            result.InterestRate.ShouldBe(0.02m);
            result.Payment.Nominal.ShouldBeApproximately(second);
        }

        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_new_rate_keeps_the_linear_repayment()
    {
        var inputs = Enumerable.Range(1, 12)
            .Select(month => new PeriodInput { InterestRate = month > 6 ? Rate.Fixed(0.24m) : null })
            .ToList();

        var results = Loans.Monthly(LoanRepaymentType.Linear, 0.12m, termInPeriods: 12).CalculatePeriods(1_200m, inputs);

        results.Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 100m);
        results[5].Interest.Nominal.ShouldBe(7m);
        results[6].Interest.Nominal.ShouldBe(12m);
        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void A_higher_rate_keeps_a_fixed_payment_and_makes_the_loan_take_longer()
    {
        // At 10 % a year 1,000 is paid off in five years of 300; at 20 % it takes seven.
        var calculator = Loans.Yearly(LoanRepaymentType.FixedPayment, 0.1m, payment: 300m);
        var higher = Enumerable.Range(1, 8).Select(_ => new PeriodInput { InterestRate = Rate.Fixed(0.2m) }).ToList();

        var results = calculator.CalculatePeriods(1_000m, higher);

        results.Select(r => r.Payment.Nominal).ShouldBe([300m, 300m, 300m, 300m, 300m, 300m, 8.4096m, 0m]);
        results.Select(r => r.ClosingBalance.Nominal)
            .ShouldBe([900m, 780m, 636m, 463.2m, 255.84m, 7.008m, 0m, 0m]);
        calculator.CalculatePeriods(1_000m, 8).Count(r => r.Payment.Nominal > 0m).ShouldBe(5);
    }

    [Fact]
    public void A_range_passed_in_without_a_rate_selector_is_rejected_and_changes_nothing()
    {
        var calculator = Loans.Yearly(LoanRepaymentType.Annuity, 0.1m, termInPeriods: 3);
        var simulation = calculator.StartSimulation(1_000m);

        Should.Throw<ArgumentException>(
            () => simulation.Next(new PeriodInput { InterestRate = Rate.Range(0.05m, 0.15m) }));

        simulation.PeriodsCompleted.ShouldBe(0);
        simulation.Next().ShouldBe(calculator.CalculateFinal(1_000m, 1));
    }

    [Fact]
    public void Every_calculation_starts_one_rate_path_with_the_loans_period()
    {
        var selector = new RecordingRateSelector();
        var calculator = new LoanCalculator(Ranged(Period.Month), selector);

        calculator.StartSimulation(1_000m);
        calculator.CalculatePeriods(1_000m, 3);

        selector.StartedPaths.ShouldBe([Period.Month, Period.Month]);
    }

    [Fact]
    public void Every_period_asks_its_path_once_for_the_annual_rates()
    {
        var selector = new RecordingRateSelector();

        var results = new LoanCalculator(Ranged(Period.Year), selector).CalculatePeriods(1_000m, 3);

        selector.Requests.ShouldBe(
        [
            (1, Rate.Range(0.12m, 0.24m), Rate.Range(0.01m, 0.03m)),
            (1, Rate.Range(0.12m, 0.24m), Rate.Range(0.01m, 0.03m)),
            (1, Rate.Range(0.12m, 0.24m), Rate.Range(0.01m, 0.03m)),
        ]);
        results.Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.12m);
        results.Select(r => r.InflationRate).ShouldAllBe(rate => rate == 0.03m);
    }

    [Fact]
    public void A_monthly_loan_converts_the_annual_rate_its_path_picks()
    {
        // The lowest rate of 12-24 % a year, nominal, is 1 % a month.
        var result = new LoanCalculator(Ranged(Period.Month), new RecordingRateSelector()).CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.01m);
    }

    private static LoanOptions Ranged(Period period) => new()
    {
        Period = period,
        AnnualInterestRate = Rate.Range(0.12m, 0.24m),
        InterestRateConvention = AnnualRateConvention.Nominal,
        AnnualInflationRate = Rate.Range(0.01m, 0.03m),
        TermInPeriods = 12,
    };
}
