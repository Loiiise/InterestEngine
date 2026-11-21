namespace InterestEngine.Loan.Tests.TestSupport;

/// <summary>Shorthands for the options and calculators the tests use.</summary>
/// <remarks>
/// Yearly loans charge their annual rate as it is, so 10 % a year keeps hand-checked figures exact. Monthly loans that
/// need exact figures use the nominal convention, under which 12 % and 24 % a year are exactly 1 % and 2 % a month.
/// </remarks>
internal static class Loans
{
    /// <summary>1.01^12 - 1: the effective annual rate of exactly 1 % a month.</summary>
    public const decimal OnePercentAMonth = 0.126825030131969720661201m;

    public static LoanOptions Options(
        LoanRepaymentType repaymentType,
        decimal annualInterestRate,
        int? termInPeriods = null,
        decimal? payment = null,
        Period period = Period.Month,
        AnnualRateConvention convention = AnnualRateConvention.Effective,
        decimal? annualInflationRate = null) =>
        new()
        {
            Period = period,
            AnnualInterestRate = Rate.Fixed(annualInterestRate),
            InterestRateConvention = convention,
            AnnualInflationRate = annualInflationRate is { } inflation ? Rate.Fixed(inflation) : null,
            RepaymentType = repaymentType,
            TermInPeriods = termInPeriods,
            Payment = payment,
        };

    public static LoanCalculator Calculator(
        LoanRepaymentType repaymentType,
        decimal annualInterestRate,
        int? termInPeriods = null,
        decimal? payment = null,
        Period period = Period.Month,
        AnnualRateConvention convention = AnnualRateConvention.Effective,
        decimal? annualInflationRate = null) =>
        new(Options(repaymentType, annualInterestRate, termInPeriods, payment, period, convention, annualInflationRate));

    /// <summary>A monthly loan at a nominal annual rate, so 12 % a year is exactly 1 % a month.</summary>
    public static LoanCalculator Monthly(
        LoanRepaymentType repaymentType,
        decimal annualInterestRate,
        int? termInPeriods = null,
        decimal? payment = null,
        decimal? annualInflationRate = null) =>
        Calculator(
            repaymentType,
            annualInterestRate,
            termInPeriods,
            payment,
            Period.Month,
            AnnualRateConvention.Nominal,
            annualInflationRate);

    /// <summary>A yearly loan, which charges its annual rate as it is.</summary>
    public static LoanCalculator Yearly(
        LoanRepaymentType repaymentType,
        decimal annualInterestRate,
        int? termInPeriods = null,
        decimal? payment = null,
        decimal? annualInflationRate = null) =>
        Calculator(
            repaymentType,
            annualInterestRate,
            termInPeriods,
            payment,
            Period.Year,
            AnnualRateConvention.Effective,
            annualInflationRate);

    /// <summary>
    /// The payment the tests give a <see cref="LoanRepaymentType.FixedPayment"/> loan when they cover every repayment
    /// type; <see langword="null"/> for the other types.
    /// </summary>
    public static decimal? PaymentFor(LoanRepaymentType repaymentType, decimal payment) =>
        repaymentType == LoanRepaymentType.FixedPayment ? payment : null;

    /// <summary>
    /// A scenario calculator with a single, independent random run that always draws <paramref name="randomFraction"/>.
    /// </summary>
    public static ScenarioLoanCalculator Scenarios(
        Rate annualInterestRate,
        Rate? annualInflationRate = null,
        LoanRepaymentType repaymentType = LoanRepaymentType.Annuity,
        int? termInPeriods = 10,
        decimal? payment = null,
        Period period = Period.Year,
        decimal randomFraction = 0.25m) =>
        new(
            new LoanOptions
            {
                Period = period,
                AnnualInterestRate = annualInterestRate,
                AnnualInflationRate = annualInflationRate,
                RepaymentType = repaymentType,
                TermInPeriods = termInPeriods,
                Payment = payment,
            },
            new StubRandomSource(randomFraction),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });
}
