namespace InterestEngine.Loan.Tests;

// Identities that hold in every period of every loan: 12,000 borrowed for three years, at 2 % inflation, with a rate
// below, at and above 0 %. A fixed-payment loan gets a term too here, so every loan is paid off in three years.
public class ConsistencyTests
{
    private const decimal Principal = 12_000m;

    public static TheoryData<LoanRepaymentType, Period, decimal> Runs => Grid.Of(
        Enum.GetValues<LoanRepaymentType>(),
        Enum.GetValues<Period>(),
        [-0.02m, 0m, 0.05m, 0.3m]);

    public static TheoryData<Period, decimal> FixedPaymentsWithoutTerm => Grid.Of(
        Enum.GetValues<Period>(),
        [-0.02m, 0m, 0.05m, 0.3m]);

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_period_adds_up(LoanRepaymentType repaymentType, Period period, decimal annualRate)
    {
        foreach (var result in Calculate(repaymentType, period, annualRate))
        {
            (result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal)
                .ShouldBeApproximately(result.ClosingBalance.Nominal, Principal);
            (result.Interest.Nominal + result.Repayment.Nominal).ShouldBeApproximately(result.Payment.Nominal, Principal);
            result.Adjustment.Nominal.ShouldBe(-result.Payment.Nominal);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_totals_are_running_sums(LoanRepaymentType repaymentType, Period period, decimal annualRate)
    {
        var results = Calculate(repaymentType, period, annualRate);

        for (var index = 0; index < results.Count; index++)
        {
            var upTo = results.Take(index + 1).ToList();
            results[index].TotalPayments.Nominal.ShouldBeApproximately(upTo.Sum(r => r.Payment.Nominal), Principal);
            results[index].TotalPayments.Real.ShouldBeApproximately(upTo.Sum(r => r.Payment.Real), Principal);
            results[index].TotalRepayments.Nominal.ShouldBeApproximately(upTo.Sum(r => r.Repayment.Nominal), Principal);
            results[index].TotalRepayments.Real.ShouldBeApproximately(upTo.Sum(r => r.Repayment.Real), Principal);
            results[index].TotalInterest.Nominal.ShouldBeApproximately(upTo.Sum(r => r.Interest.Nominal), Principal);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void A_payment_is_never_below_zero_nor_more_than_is_owed(
        LoanRepaymentType repaymentType,
        Period period,
        decimal annualRate)
    {
        foreach (var result in Calculate(repaymentType, period, annualRate))
        {
            var debt = result.OpeningBalance.Nominal;
            result.Payment.Nominal.ShouldBeGreaterThanOrEqualTo(0m);
            result.Payment.Nominal.ShouldBeLessThanOrEqualTo(Math.Max(debt + debt * result.InterestRate, 0m));
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_loan_is_paid_off_at_the_end_of_its_term(
        LoanRepaymentType repaymentType,
        Period period,
        decimal annualRate)
    {
        var results = Calculate(repaymentType, period, annualRate);
        var term = Term(period);

        results.Take(term - 1).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt > 0m);
        results.Skip(term - 1).Select(r => r.ClosingBalance.Nominal).ShouldAllBe(debt => debt == 0m);
        results[^1].TotalRepayments.Nominal.ShouldBeApproximately(Principal);
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void The_real_values_are_the_nominal_ones_deflated_at_the_end_of_the_period(
        LoanRepaymentType repaymentType,
        Period period,
        decimal annualRate)
    {
        foreach (var result in Calculate(repaymentType, period, annualRate))
        {
            result.Payment.Real.ShouldBe(result.Payment.Nominal / result.PriceIndex);
            result.Repayment.Real.ShouldBe(result.Repayment.Nominal / result.PriceIndex);
            result.Interest.Real.ShouldBe(result.Interest.Nominal / result.PriceIndex);
            result.ClosingBalance.Real.ShouldBe(result.ClosingBalance.Nominal / result.PriceIndex);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Every_period_reports_the_annual_rates_per_period(
        LoanRepaymentType repaymentType,
        Period period,
        decimal annualRate)
    {
        var interestRate = AnnualRates.ToPeriodRate(annualRate, period, AnnualRateConvention.Effective);
        var inflationRate = AnnualRates.ToPeriodRate(0.02m, period, AnnualRateConvention.Effective);

        foreach (var result in Calculate(repaymentType, period, annualRate))
        {
            result.InterestRate.ShouldBe(interestRate);
            result.InflationRate.ShouldBe(inflationRate);
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void Calculating_step_by_step_gives_the_same_results(
        LoanRepaymentType repaymentType,
        Period period,
        decimal annualRate)
    {
        var calculator = Calculator(repaymentType, period, annualRate);
        var simulation = calculator.StartSimulation(Principal);

        var periods = Term(period) + 2;
        for (var number = 1; number <= periods; number++)
        {
            simulation.Next();
        }

        simulation.Results.ShouldBe(calculator.CalculatePeriods(Principal, periods));
    }

    [Theory]
    [MemberData(nameof(FixedPaymentsWithoutTerm))]
    public void A_fixed_payment_without_a_term_adds_up_until_it_is_paid_off(Period period, decimal annualRate)
    {
        var payment = period == Period.Month ? 400m : 5_000m;
        var results = Loans.Calculator(LoanRepaymentType.FixedPayment, annualRate, payment: payment, period: period)
            .CalculatePeriods(Principal, period == Period.Month ? 120 : 10);

        var paidOff = results.ToList().FindIndex(r => r.ClosingBalance.Nominal == 0m);
        paidOff.ShouldBeGreaterThan(0);
        results.Take(paidOff).Select(r => r.Payment.Nominal).ShouldAllBe(paid => paid == payment);
        results[paidOff].Payment.Nominal.ShouldBeLessThanOrEqualTo(payment);
        results.Skip(paidOff + 1).Select(r => r.Payment.Nominal).ShouldAllBe(paid => paid == 0m);
        results[^1].TotalRepayments.Nominal.ShouldBeApproximately(Principal);
        foreach (var result in results)
        {
            (result.OpeningBalance.Nominal + result.Adjustment.Nominal + result.Interest.Nominal)
                .ShouldBeApproximately(result.ClosingBalance.Nominal, Principal);
        }
    }

    private static int Term(Period period) => period == Period.Month ? 36 : 3;

    private static LoanCalculator Calculator(LoanRepaymentType repaymentType, Period period, decimal annualRate) =>
        Loans.Calculator(
            repaymentType,
            annualRate,
            termInPeriods: Term(period),
            payment: Loans.PaymentFor(repaymentType, period == Period.Month ? 300m : 3_000m),
            period: period,
            annualInflationRate: 0.02m);

    /// <summary>The term and two periods after it.</summary>
    private static IReadOnlyList<LoanPeriodResult> Calculate(
        LoanRepaymentType repaymentType,
        Period period,
        decimal annualRate) =>
        Calculator(repaymentType, period, annualRate).CalculatePeriods(Principal, Term(period) + 2);
}
