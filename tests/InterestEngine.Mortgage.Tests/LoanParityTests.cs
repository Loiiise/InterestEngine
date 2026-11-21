using InterestEngine.Loan;

namespace InterestEngine.Mortgage.Tests;

// A mortgage runs every loan part as a loan, passing it the annual rates it picked, so each part is exactly the loan
// it describes: a monthly loan at the mortgage's convention, with the part's principal, repayment type and term.
public class LoanParityTests
{
    public static TheoryData<MortgageRepaymentType, decimal, int> Parts => Grid.Of(
        Enum.GetValues<MortgageRepaymentType>(),
        [0m, 0.048m, 0.12m],
        [1, 12, 360]);

    [Theory]
    [MemberData(nameof(Parts))]
    public void A_mortgage_of_one_part_is_a_loan(MortgageRepaymentType repaymentType, decimal annualRate, int months)
    {
        var mortgage = Mortgages.Calculator(repaymentType, annualRate, months).CalculatePeriods(250_000m, months);
        var loan = Loan(repaymentType, annualRate, months).CalculatePeriods(250_000m, months);

        mortgage.Select(month => month.Parts.Single()).ShouldBe(loan);
        mortgage.Select(month => month.Payment).ShouldBe(loan.Select(month => month.Payment));
        mortgage.Select(month => month.ClosingBalance).ShouldBe(loan.Select(month => month.ClosingBalance));
    }

    [Fact]
    public void Every_part_of_a_mortgage_is_a_loan_of_its_own()
    {
        var options = Mortgages.Options(
            MortgageRepaymentType.Annuity,
            0.048m,
            additionalParts: [Mortgages.Part(100_000m, MortgageRepaymentType.InterestOnly, 0.06m, termInMonths: 120)]);

        var mortgage = new MortgageCalculator(options).CalculatePeriods(250_000m, 130);

        mortgage.Select(month => month.Parts[0])
            .ShouldBe(Loan(MortgageRepaymentType.Annuity, 0.048m, 360).CalculatePeriods(150_000m, 130));
        mortgage.Select(month => month.Parts[1])
            .ShouldBe(Loan(MortgageRepaymentType.InterestOnly, 0.06m, 120).CalculatePeriods(100_000m, 130));
    }

    [Fact]
    public void Every_part_shares_the_inflation_of_the_mortgage()
    {
        var options = Mortgages.Options(
            MortgageRepaymentType.Linear,
            0.048m,
            annualInflationRate: Mortgages.OnePercentAMonth);
        var loanOptions = Loan(MortgageRepaymentType.Linear, 0.048m, 360).Options with
        {
            AnnualInflationRate = Rate.Fixed(Mortgages.OnePercentAMonth),
        };

        var mortgage = new MortgageCalculator(options).CalculatePeriods(250_000m, 24);

        mortgage.Select(month => month.Parts[0]).ShouldBe(new LoanCalculator(loanOptions).CalculatePeriods(250_000m, 24));
    }

    [Fact]
    public void An_extra_repayment_goes_to_the_loan_of_the_main_part()
    {
        var mortgage = Mortgages.Calculator(MortgageRepaymentType.Annuity, 0.12m, termInMonths: 120)
            .StartSimulation(100_000m);
        var loan = Loan(MortgageRepaymentType.Annuity, 0.12m, 120).StartSimulation(100_000m);
        mortgage.Run(12);
        loan.Run(12);

        mortgage.Adjust(-10_000m);
        loan.Adjust(-10_000m);
        mortgage.Run(12);
        loan.Run(12);

        mortgage.Results.Select(month => month.Parts[0]).ShouldBe(loan.Results);
    }

    [Fact]
    public void A_variable_rate_reaches_the_loan_as_the_annual_rate_of_every_month()
    {
        // Fixed for a month at a time: the agreed 4.8 % in the first month, the follow-up rate passed in after that.
        var options = Mortgages.Options(
            MortgageRepaymentType.Annuity,
            0.048m,
            fixedRatePeriodInMonths: 1,
            followUpAnnualInterestRate: 0.06m);
        decimal[] followUpRates = [0.06m, 0.03m, 0.09m, 0.06m, 0.012m, 0.12m];

        var mortgage = new MortgageCalculator(options).CalculatePeriods(
            250_000m,
            followUpRates.Select(rate => new PeriodInput { InterestRate = Rate.Fixed(rate) }).ToList());
        var loan = Loan(MortgageRepaymentType.Annuity, 0.048m, 360).CalculatePeriods(
            250_000m,
            followUpRates
                .Select((rate, index) => new PeriodInput { InterestRate = Rate.Fixed(index == 0 ? 0.048m : rate) })
                .ToList());

        mortgage.Select(month => month.Parts[0]).ShouldBe(loan);
    }

    /// <summary>The loan a loan part describes: monthly, at the nominal convention the test mortgages use.</summary>
    private static LoanCalculator Loan(MortgageRepaymentType repaymentType, decimal annualRate, int months) =>
        new(new LoanOptions
        {
            Period = Period.Month,
            AnnualInterestRate = Rate.Fixed(annualRate),
            InterestRateConvention = AnnualRateConvention.Nominal,
            RepaymentType = repaymentType switch
            {
                MortgageRepaymentType.Annuity => LoanRepaymentType.Annuity,
                MortgageRepaymentType.Linear => LoanRepaymentType.Linear,
                MortgageRepaymentType.InterestOnly => LoanRepaymentType.InterestOnly,
                _ => throw new ArgumentOutOfRangeException(nameof(repaymentType)),
            },
            TermInPeriods = months,
        });
}
