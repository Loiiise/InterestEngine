namespace InterestEngine.Mortgage.Tests;

// 12 % a year, nominal, is exactly 1 % a month; 24 % is 2 %, 36 % is 3 % and 48 % is 4 %.
public class FixedRatePeriodTests
{
    [Fact]
    public void The_agreed_rate_holds_for_the_first_fixed_rate_period_and_the_follow_up_rate_after_it()
    {
        var results = Mortgages.Calculator(
                MortgageRepaymentType.Linear,
                0.12m,
                termInMonths: 12,
                fixedRatePeriodInMonths: 6,
                followUpAnnualInterestRate: 0.24m)
            .CalculatePeriods(1_200m, 12);

        results.Select(r => r.InterestRate)
            .ShouldBe([0.01m, 0.01m, 0.01m, 0.01m, 0.01m, 0.01m, 0.02m, 0.02m, 0.02m, 0.02m, 0.02m, 0.02m]);
        results.Select(r => r.Interest.Nominal).ShouldBe([12m, 11m, 10m, 9m, 8m, 7m, 12m, 10m, 8m, 6m, 4m, 2m]);
        results.Select(r => r.Repayment.Nominal).ShouldAllBe(repayment => repayment == 100m);
    }

    [Fact]
    public void A_new_rate_gives_a_new_annuity_payment_for_the_remaining_debt_and_term()
    {
        // 12 % for the first 5 of 30 years, then 6 %.
        var results = Mortgages.Calculator(
                MortgageRepaymentType.Annuity,
                0.12m,
                fixedRatePeriodInMonths: 60,
                followUpAnnualInterestRate: 0.06m)
            .CalculatePeriods(200_000m, 360);

        var firstPayment = Oracle.AnnuityPayment(200_000m, 0.01m, 360);
        var debt = MortgageOracle.AnnuityDebt(200_000m, 0.01m, 360, 60);
        var secondPayment = Oracle.AnnuityPayment(debt, 0.005m, 300);
        foreach (var result in results.Take(60))
        {
            result.Payment.Nominal.ShouldBeApproximately(firstPayment);
        }

        results[59].ClosingBalance.Nominal.ShouldBeApproximately(debt, 200_000m);
        foreach (var result in results.Skip(60))
        {
            result.Payment.Nominal.ShouldBeApproximately(secondPayment);
        }

        results[^1].ClosingBalance.Nominal.ShouldBe(0m);
    }

    [Fact]
    public void An_interest_only_payment_follows_the_new_rate()
    {
        var results = Mortgages.Calculator(
                MortgageRepaymentType.InterestOnly,
                0.12m,
                termInMonths: 12,
                fixedRatePeriodInMonths: 6,
                followUpAnnualInterestRate: 0.24m)
            .CalculatePeriods(1_200m, 12);

        results.Select(r => r.Payment.Nominal)
            .ShouldBe([12m, 12m, 12m, 12m, 12m, 12m, 24m, 24m, 24m, 24m, 24m, 1_224m]);
    }

    [Fact]
    public void Without_a_fixed_rate_period_the_agreed_rate_holds_for_the_whole_term() =>
        Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 24, followUpAnnualInterestRate: 0.24m)
            .CalculatePeriods(1_200m, 24)
            .Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.01m);

    [Fact]
    public void A_fixed_rate_period_longer_than_the_term_keeps_the_agreed_rate() =>
        Mortgages.Calculator(
                MortgageRepaymentType.InterestOnly,
                0.12m,
                termInMonths: 24,
                fixedRatePeriodInMonths: 36,
                followUpAnnualInterestRate: 0.24m)
            .CalculatePeriods(1_200m, 24)
            .Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.01m);

    [Fact]
    public void Without_a_follow_up_rate_a_part_is_fixed_again_at_its_agreed_rate() =>
        Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 12, fixedRatePeriodInMonths: 3)
            .CalculatePeriods(1_200m, 12)
            .Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.01m);

    [Fact]
    public void A_part_is_fixed_again_at_the_follow_up_rate_of_the_first_month_of_each_fixed_rate_period()
    {
        // Fixed for 3 months, so only the follow-up rates of months 4, 7 and 10 count: the 36 % passed in for month 4
        // does, the 48 % passed in for month 8 doesn't.
        var calculator = Mortgages.Calculator(
            MortgageRepaymentType.Linear,
            0.12m,
            termInMonths: 12,
            fixedRatePeriodInMonths: 3,
            followUpAnnualInterestRate: 0.24m);

        var results = calculator.CalculatePeriods(1_200m, Inputs(12, (4, 0.36m), (8, 0.48m)));

        results.Select(r => r.InterestRate)
            .ShouldBe([0.01m, 0.01m, 0.01m, 0.03m, 0.03m, 0.03m, 0.02m, 0.02m, 0.02m, 0.02m, 0.02m, 0.02m]);
        results.Select(r => r.Interest.Nominal).ShouldBe([12m, 11m, 10m, 27m, 24m, 21m, 12m, 10m, 8m, 6m, 4m, 2m]);
    }

    [Fact]
    public void Without_a_follow_up_rate_a_rate_passed_in_holds_for_one_fixed_rate_period()
    {
        var calculator = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 12, fixedRatePeriodInMonths: 3);

        var results = calculator.CalculatePeriods(1_200m, Inputs(12, (4, 0.36m)));

        results.Select(r => r.InterestRate)
            .ShouldBe([0.01m, 0.01m, 0.01m, 0.03m, 0.03m, 0.03m, 0.01m, 0.01m, 0.01m, 0.01m, 0.01m, 0.01m]);
    }

    [Fact]
    public void A_fixed_rate_period_of_one_month_makes_the_rate_variable()
    {
        var calculator = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 4, fixedRatePeriodInMonths: 1);

        var results = calculator.CalculatePeriods(1_000m, Inputs(4, (1, 0.24m), (2, 0.36m), (3, 0.48m), (4, 0.24m)));

        results.Select(r => r.InterestRate).ShouldBe([0.01m, 0.03m, 0.04m, 0.02m]);
    }

    [Fact]
    public void A_rate_passed_in_does_not_change_a_fixed_rate()
    {
        var calculator = Mortgages.Calculator(MortgageRepaymentType.InterestOnly, 0.12m, termInMonths: 3);

        var results = calculator.CalculatePeriods(1_000m, Inputs(3, (1, 0.24m), (2, 0.36m), (3, 0.48m)));

        results.Select(r => r.InterestRate).ShouldAllBe(rate => rate == 0.01m);
    }

    [Fact]
    public void The_follow_up_rate_follows_the_interest_rate_convention()
    {
        var results = Mortgages.Calculator(
                MortgageRepaymentType.InterestOnly,
                Mortgages.OnePercentAMonth,
                termInMonths: 4,
                fixedRatePeriodInMonths: 2,
                followUpAnnualInterestRate: Mortgages.TwoPercentAMonth,
                convention: AnnualRateConvention.Effective)
            .CalculatePeriods(1_000m, 4);

        results[0].InterestRate.ShouldBe(0.01m, 1e-25m);
        results[1].InterestRate.ShouldBe(0.01m, 1e-25m);
        results[2].InterestRate.ShouldBe(0.02m, 1e-25m);
        results[3].InterestRate.ShouldBe(0.02m, 1e-25m);
    }

    /// <summary>An input for every month, passing in an annual interest rate for the months given.</summary>
    private static List<PeriodInput> Inputs(int months, params (int Month, decimal AnnualRate)[] rates) =>
    [
        .. Enumerable.Range(1, months).Select(month => rates.Any(rate => rate.Month == month)
            ? new PeriodInput { InterestRate = Rate.Fixed(rates.Single(rate => rate.Month == month).AnnualRate) }
            : new PeriodInput()),
    ];
}
