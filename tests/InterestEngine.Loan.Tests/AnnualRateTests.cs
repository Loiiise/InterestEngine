namespace InterestEngine.Loan.Tests;

// Every rate is annual and turns into a rate per period by the loan's convention; inflation is always effective.
public class AnnualRateTests
{
    public static TheoryData<AnnualRateConvention> Conventions => [.. Enum.GetValues<AnnualRateConvention>()];

    public static TheoryData<decimal> NominalRates => [-0.12m, 0m, 0.012m, 0.06m, 0.12m, 0.24m];

    [Fact]
    public void Unset_options_make_an_effective_annuity_without_inflation()
    {
        var options = new LoanOptions { Period = Period.Month, AnnualInterestRate = Rate.Fixed(0.05m) };

        options.InterestRateConvention.ShouldBe(AnnualRateConvention.Effective);
        options.RepaymentType.ShouldBe(LoanRepaymentType.Annuity);
        options.AnnualInflationRate.ShouldBeNull();
        options.TermInPeriods.ShouldBeNull();
        options.Payment.ShouldBeNull();
    }

    [Fact]
    public void An_effective_annual_rate_compounds_over_the_months()
    {
        var result = Loans.Calculator(LoanRepaymentType.Annuity, Loans.OnePercentAMonth, termInPeriods: 12)
            .CalculateFinal(1_200m, 1);

        result.InterestRate.ShouldBe(0.01m, 1e-25m);
    }

    [Theory]
    [MemberData(nameof(NominalRates))]
    public void A_nominal_annual_rate_is_split_evenly_over_the_months(decimal annualRate) =>
        Loans.Monthly(LoanRepaymentType.Annuity, annualRate, termInPeriods: 12).CalculateFinal(1_200m, 1)
            .InterestRate.ShouldBe(annualRate / 12m);

    [Theory]
    [MemberData(nameof(Conventions))]
    public void A_yearly_loan_charges_the_annual_rate_whatever_the_convention(AnnualRateConvention convention) =>
        Loans.Calculator(LoanRepaymentType.Annuity, 0.07m, termInPeriods: 5, period: Period.Year, convention: convention)
            .CalculateFinal(1_000m, 1).InterestRate.ShouldBe(0.07m);

    [Theory]
    [MemberData(nameof(Conventions))]
    public void A_rate_passed_in_follows_the_convention_too(AnnualRateConvention convention)
    {
        var result = Loans.Calculator(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 12, convention: convention)
            .CalculateFinal(1_200m, [new PeriodInput { InterestRate = Rate.Fixed(0.24m) }]);

        result.InterestRate.ShouldBe(AnnualRates.ToPeriodRate(0.24m, Period.Month, convention));
    }

    [Fact]
    public void An_effective_rate_costs_less_than_the_same_nominal_rate()
    {
        var effective = Loans.Calculator(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 12).CalculateFinal(10_000m, 12);
        var nominal = Loans.Monthly(LoanRepaymentType.Annuity, 0.12m, termInPeriods: 12).CalculateFinal(10_000m, 12);

        effective.TotalInterest.Nominal.ShouldBeLessThan(nominal.TotalInterest.Nominal);
    }
}
