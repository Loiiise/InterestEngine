namespace InterestEngine.Loan.Tests;

// What every loan has in common: the amount borrowed, the debt as balance, interest on it, and the engine contract.
public class LoanCalculatorTests
{
    public static TheoryData<Period> Periods => [.. Enum.GetValues<Period>()];

    public static TheoryData<LoanRepaymentType> RepaymentTypes => [.. Enum.GetValues<LoanRepaymentType>()];

    [Theory]
    [MemberData(nameof(Periods))]
    public void Period_comes_from_the_options(Period period) =>
        Loans.Calculator(LoanRepaymentType.Annuity, 0.05m, termInPeriods: 12, period: period).Period.ShouldBe(period);

    [Fact]
    public void Keeps_its_options()
    {
        var options = Loans.Options(LoanRepaymentType.Linear, 0.05m, termInPeriods: 24);

        new LoanCalculator(options).Options.ShouldBe(options);
    }

    [Fact]
    public void The_starting_amount_is_the_amount_borrowed()
    {
        var result = Loans.Yearly(LoanRepaymentType.Annuity, 0.1m, termInPeriods: 5).CalculateFinal(10_000m, 1);

        result.PeriodNumber.ShouldBe(1);
        result.OpeningBalance.ShouldBe(new Amount(10_000m, 10_000m));
        result.InterestRate.ShouldBe(0.1m);
        result.Interest.Nominal.ShouldBe(1_000m);
    }

    [Fact]
    public void The_balances_are_the_debt_still_owed()
    {
        // 1,000 over 4 years at 10 %: 250 repaid every year.
        var results = Loans.Yearly(LoanRepaymentType.Linear, 0.1m, termInPeriods: 4).CalculatePeriods(1_000m, 4);

        results.Select(r => r.OpeningBalance.Nominal).ShouldBe([1_000m, 750m, 500m, 250m]);
        results.Select(r => r.ClosingBalance.Nominal).ShouldBe([750m, 500m, 250m, 0m]);
    }

    [Fact]
    public void The_interest_is_charged_on_the_debt_still_owed()
    {
        var results = Loans.Yearly(LoanRepaymentType.Linear, 0.1m, termInPeriods: 4).CalculatePeriods(1_000m, 4);

        results.Select(r => r.Interest.Nominal).ShouldBe([100m, 75m, 50m, 25m]);
        results[^1].TotalInterest.Nominal.ShouldBe(250m);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void The_adjustment_is_the_payment_going_out(LoanRepaymentType repaymentType)
    {
        var results = Loans.Monthly(repaymentType, 0.06m, termInPeriods: 24, payment: Loans.PaymentFor(repaymentType, 500m))
            .CalculatePeriods(10_000m, 24);

        foreach (var result in results)
        {
            result.Adjustment.Nominal.ShouldBe(-result.Payment.Nominal);
        }

        results[^1].TotalAdjustments.Nominal.ShouldBe(-results[^1].TotalPayments.Nominal);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Calculating_step_by_step_gives_the_same_results(LoanRepaymentType repaymentType)
    {
        var calculator = Loans.Monthly(repaymentType, 0.06m, termInPeriods: 24, payment: Loans.PaymentFor(repaymentType, 500m));
        var simulation = calculator.StartSimulation(10_000m);

        for (var period = 1; period <= 30; period++)
        {
            simulation.Next();
        }

        simulation.PeriodsCompleted.ShouldBe(30);
        simulation.Results.ShouldBe(calculator.CalculatePeriods(10_000m, 30));
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void The_final_result_is_the_last_period(LoanRepaymentType repaymentType)
    {
        var calculator = Loans.Monthly(repaymentType, 0.06m, termInPeriods: 24, payment: Loans.PaymentFor(repaymentType, 500m));

        calculator.CalculateFinal(10_000m, 18).ShouldBe(calculator.CalculatePeriods(10_000m, 18)[^1]);
    }

    [Fact]
    public void A_calculator_can_be_used_again()
    {
        var calculator = Loans.Monthly(LoanRepaymentType.Annuity, 0.06m, termInPeriods: 24);

        var first = calculator.CalculatePeriods(10_000m, 24);
        var second = calculator.CalculatePeriods(10_000m, 24);

        second.ShouldBe(first);
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void Nothing_borrowed_owes_and_pays_nothing(LoanRepaymentType repaymentType)
    {
        var results = Loans.Monthly(repaymentType, 0.06m, termInPeriods: 12, payment: Loans.PaymentFor(repaymentType, 100m))
            .CalculatePeriods(0m, 13);

        foreach (var result in results)
        {
            result.Payment.ShouldBe(new Amount(0m, 0m));
            result.Interest.ShouldBe(new Amount(0m, 0m));
            result.ClosingBalance.ShouldBe(new Amount(0m, 0m));
        }
    }

    [Theory]
    [MemberData(nameof(RepaymentTypes))]
    public void A_starting_amount_below_zero_owes_nothing_and_pays_nothing(LoanRepaymentType repaymentType)
    {
        // At 0 % the amount below zero stays as it is.
        var results = Loans.Monthly(repaymentType, 0m, termInPeriods: 12, payment: Loans.PaymentFor(repaymentType, 100m))
            .CalculatePeriods(-1_000m, 13);

        results.Select(r => r.Payment.Nominal).ShouldAllBe(payment => payment == 0m);
        results.Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == -1_000m);
    }

    [Fact]
    public void The_results_report_the_rate_per_period()
    {
        var result = Loans.Monthly(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 12).CalculateFinal(1_000m, 1);

        result.InterestRate.ShouldBe(0.01m);
        result.RealInterestRate.ShouldBe(0.01m);
        result.Interest.Nominal.ShouldBe(10m);
    }

    [Fact]
    public void The_payment_and_the_repayment_add_up_period_by_period()
    {
        var results = Loans.Yearly(LoanRepaymentType.Linear, 0.1m, termInPeriods: 4).CalculatePeriods(1_000m, 4);

        results.Select(r => r.TotalPayments.Nominal).ShouldBe([350m, 675m, 975m, 1_250m]);
        results.Select(r => r.TotalRepayments.Nominal).ShouldBe([250m, 500m, 750m, 1_000m]);
    }
}
