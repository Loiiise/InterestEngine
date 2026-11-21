namespace InterestEngine.Loan.Tests;

// The constructor checks every option up front. An invalid combination is an ArgumentException itself, not one of the
// exceptions derived from it.
public class ValidationTests
{
    public static TheoryData<LoanRepaymentType> RepaymentTypesWithATerm =>
        [LoanRepaymentType.Annuity, LoanRepaymentType.Linear, LoanRepaymentType.InterestOnly];

    public static TheoryData<LoanRepaymentType, int> TermsShorterThanAPeriod => Grid.Of(
        Enum.GetValues<LoanRepaymentType>(),
        [0, -1]);

    public static TheoryData<decimal> PaymentsOfZeroOrLess => [0m, -100m];

    public static TheoryData<string, LoanOptions> InvalidOptions => new()
    {
        { "an undefined period", Annuity() with { Period = (Period)99 } },
        { "an undefined convention", Annuity() with { InterestRateConvention = (AnnualRateConvention)99 } },
        { "an undefined repayment type", Annuity() with { RepaymentType = (LoanRepaymentType)99 } },
        { "a term of 0", Annuity() with { TermInPeriods = 0 } },
        { "no term", Annuity() with { TermInPeriods = null } },
        { "a payment of an annuity", Annuity() with { Payment = 100m } },
        { "no payment of a fixed-payment loan", FixedPayment() with { Payment = null } },
        { "a payment of 0", FixedPayment() with { Payment = 0m } },
        { "a range of interest", Annuity() with { AnnualInterestRate = Rate.Range(0.03m, 0.06m) } },
        { "a range of inflation", Annuity() with { AnnualInflationRate = Rate.Range(0m, 0.02m) } },
    };

    [Fact]
    public void Requires_options() =>
        Should.Throw<ArgumentNullException>(() => new LoanCalculator(null!)).ParamName.ShouldBe("options");

    [Fact]
    public void Rejects_an_undefined_period() =>
        Should.Throw<ArgumentOutOfRangeException>(() => new LoanCalculator(Annuity() with { Period = (Period)99 }));

    [Fact]
    public void Rejects_an_undefined_interest_rate_convention() =>
        Should.Throw<ArgumentOutOfRangeException>(
            () => new LoanCalculator(Annuity() with { InterestRateConvention = (AnnualRateConvention)99 }));

    [Fact]
    public void Rejects_an_undefined_repayment_type() =>
        Should.Throw<ArgumentOutOfRangeException>(
            () => new LoanCalculator(Annuity() with { RepaymentType = (LoanRepaymentType)99 }));

    [Theory]
    [MemberData(nameof(TermsShorterThanAPeriod))]
    public void Rejects_a_term_shorter_than_a_period(LoanRepaymentType repaymentType, int termInPeriods) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new LoanCalculator(
            Loans.Options(repaymentType, 0.05m, termInPeriods, Loans.PaymentFor(repaymentType, 100m))));

    [Theory]
    [MemberData(nameof(PaymentsOfZeroOrLess))]
    public void Rejects_a_fixed_payment_of_zero_or_less(decimal payment) =>
        Should.Throw<ArgumentOutOfRangeException>(
            () => new LoanCalculator(FixedPayment() with { Payment = payment }));

    [Theory]
    [MemberData(nameof(RepaymentTypesWithATerm))]
    public void An_annuity_linear_or_interest_only_loan_needs_a_term(LoanRepaymentType repaymentType) =>
        Should.Throw<ArgumentException>(() => new LoanCalculator(Loans.Options(repaymentType, 0.05m)))
            .ShouldBeOfType<ArgumentException>();

    [Theory]
    [MemberData(nameof(RepaymentTypesWithATerm))]
    public void Only_a_fixed_payment_loan_takes_a_payment(LoanRepaymentType repaymentType) =>
        Should.Throw<ArgumentException>(
                () => new LoanCalculator(Loans.Options(repaymentType, 0.05m, termInPeriods: 12, payment: 100m)))
            .ShouldBeOfType<ArgumentException>();

    [Fact]
    public void A_fixed_payment_loan_needs_a_payment() =>
        Should.Throw<ArgumentException>(() => new LoanCalculator(FixedPayment() with { Payment = null }))
            .ShouldBeOfType<ArgumentException>();

    [Fact]
    public void A_fixed_payment_loan_needs_no_term() =>
        Should.NotThrow(() => new LoanCalculator(FixedPayment()));

    [Fact]
    public void A_fixed_payment_loan_may_have_a_term() =>
        Should.NotThrow(() => new LoanCalculator(FixedPayment() with { TermInPeriods = 12 }));

    [Fact]
    public void A_range_of_interest_needs_a_rate_selector() =>
        Should.Throw<ArgumentException>(
                () => new LoanCalculator(Annuity() with { AnnualInterestRate = Rate.Range(0.03m, 0.06m) }))
            .ShouldBeOfType<ArgumentException>();

    [Fact]
    public void A_range_of_inflation_needs_a_rate_selector() =>
        Should.Throw<ArgumentException>(
                () => new LoanCalculator(Annuity() with { AnnualInflationRate = Rate.Range(0m, 0.02m) }))
            .ShouldBeOfType<ArgumentException>();

    [Fact]
    public void A_rate_selector_takes_ranges() =>
        Should.NotThrow(() => new LoanCalculator(
            Annuity() with { AnnualInterestRate = Rate.Range(0.03m, 0.06m), AnnualInflationRate = Rate.Range(0m, 0.02m) },
            new ScenarioRateSelector(Scenario.Average)));

    [Fact]
    public void The_scenario_calculator_takes_ranges() =>
        Should.NotThrow(() => new ScenarioLoanCalculator(
            Annuity() with { AnnualInterestRate = Rate.Range(0.03m, 0.06m), AnnualInflationRate = Rate.Range(0m, 0.02m) }));

    [Theory]
    [MemberData(nameof(InvalidOptions))]
    public void Every_rejection_names_the_options(string because, LoanOptions options)
    {
        var exception = Should.Throw<ArgumentException>(() => new LoanCalculator(options), because);

        exception.ParamName.ShouldBe("options");
    }

    private static LoanOptions Annuity() => Loans.Options(LoanRepaymentType.Annuity, 0.05m, termInPeriods: 12);

    private static LoanOptions FixedPayment() => Loans.Options(LoanRepaymentType.FixedPayment, 0.05m, payment: 100m);
}
