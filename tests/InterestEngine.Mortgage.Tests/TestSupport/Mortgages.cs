namespace InterestEngine.Mortgage.Tests.TestSupport;

/// <summary>Shorthands for the options and calculators the tests use.</summary>
/// <remarks>
/// Annual interest rates are nominal unless a test says otherwise, so 1.2 %, 6 %, 12 % and 24 % a year are exactly
/// 0.1 %, 0.5 %, 1 % and 2 % a month.
/// </remarks>
internal static class Mortgages
{
    /// <summary>
    /// 1.01^12 - 1: the effective annual rate of exactly 1 % a month, so monthly inflation, and interest under the
    /// effective convention, stay exact.
    /// </summary>
    public const decimal OnePercentAMonth = 0.126825030131969720661201m;

    /// <summary>1.02^12 - 1: the effective annual rate of exactly 2 % a month.</summary>
    public const decimal TwoPercentAMonth = 0.268241794562545318301696m;

    public static MortgageOptions Options(
        MortgageRepaymentType repaymentType,
        decimal annualInterestRate,
        int termInMonths = 360,
        int? fixedRatePeriodInMonths = null,
        decimal? followUpAnnualInterestRate = null,
        decimal? annualInflationRate = null,
        AnnualRateConvention convention = AnnualRateConvention.Nominal,
        IReadOnlyList<MortgagePart>? additionalParts = null) =>
        new()
        {
            RepaymentType = repaymentType,
            AnnualInterestRate = annualInterestRate,
            TermInMonths = termInMonths,
            FixedRatePeriodInMonths = fixedRatePeriodInMonths,
            AdditionalParts = additionalParts ?? [],
            FollowUpAnnualInterestRate = followUpAnnualInterestRate is { } followUp ? Rate.Fixed(followUp) : null,
            InterestRateConvention = convention,
            AnnualInflationRate = annualInflationRate is { } inflation ? Rate.Fixed(inflation) : null,
        };

    public static MortgageCalculator Calculator(
        MortgageRepaymentType repaymentType,
        decimal annualInterestRate,
        int termInMonths = 360,
        int? fixedRatePeriodInMonths = null,
        decimal? followUpAnnualInterestRate = null,
        decimal? annualInflationRate = null,
        AnnualRateConvention convention = AnnualRateConvention.Nominal,
        IReadOnlyList<MortgagePart>? additionalParts = null) =>
        new(Options(
            repaymentType,
            annualInterestRate,
            termInMonths,
            fixedRatePeriodInMonths,
            followUpAnnualInterestRate,
            annualInflationRate,
            convention,
            additionalParts));

    public static MortgagePart Part(
        decimal principal,
        MortgageRepaymentType repaymentType,
        decimal annualInterestRate,
        int termInMonths = 360,
        int? fixedRatePeriodInMonths = null) =>
        new()
        {
            Principal = principal,
            RepaymentType = repaymentType,
            AnnualInterestRate = annualInterestRate,
            TermInMonths = termInMonths,
            FixedRatePeriodInMonths = fixedRatePeriodInMonths,
        };

    /// <summary>
    /// A scenario calculator with a single, independent random run that draws <paramref name="randomFractions"/> in
    /// order and then keeps repeating the last one; always 0.25 when none are given.
    /// </summary>
    public static ScenarioMortgageCalculator Scenarios(MortgageOptions options, params decimal[] randomFractions) =>
        new(
            options,
            new StubRandomSource(randomFractions.Length > 0 ? randomFractions : [0.25m]),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });

    /// <summary>The annual inflation a monthly inflation compounds to: (1 + π)^12 - 1.</summary>
    public static decimal AnnualInflation(PeriodResult result) => DecimalMath.Pow(1m + result.InflationRate, 12) - 1m;
}
