namespace InterestEngine.CompoundInterest.Tests.TestSupport;

/// <summary>Shorthands for the options and calculators the tests use.</summary>
internal static class Calculators
{
    /// <summary>1.01^12 - 1: the effective annual rate of exactly 1 % a month, so monthly expectations stay exact.</summary>
    public const decimal OnePercentAMonth = 0.126825030131969720661201m;

    public static CompoundInterestOptions Options(
        decimal annualInterestRate,
        Period period = Period.Year,
        decimal contribution = 0m,
        ContributionTiming timing = ContributionTiming.Start,
        decimal annualContributionIncrease = 0m,
        decimal? annualInflationRate = null,
        AnnualRateConvention convention = AnnualRateConvention.Effective,
        decimal contributionInflationLinkage = 0m) =>
        new()
        {
            Period = period,
            AnnualInterestRate = Rate.Fixed(annualInterestRate),
            InterestRateConvention = convention,
            AnnualInflationRate = annualInflationRate is { } inflation ? Rate.Fixed(inflation) : null,
            Contribution = contribution,
            ContributionTiming = timing,
            AnnualContributionIncrease = annualContributionIncrease,
            ContributionInflationLinkage = contributionInflationLinkage,
        };

    public static CompoundInterestCalculator Calculator(
        decimal annualInterestRate,
        Period period = Period.Year,
        decimal contribution = 0m,
        ContributionTiming timing = ContributionTiming.Start,
        decimal annualContributionIncrease = 0m,
        decimal? annualInflationRate = null,
        AnnualRateConvention convention = AnnualRateConvention.Effective,
        decimal contributionInflationLinkage = 0m) =>
        new(Options(
            annualInterestRate,
            period,
            contribution,
            timing,
            annualContributionIncrease,
            annualInflationRate,
            convention,
            contributionInflationLinkage));

    /// <summary>
    /// A scenario calculator with a single, independent random run that always draws <paramref name="randomFraction"/>.
    /// </summary>
    public static ScenarioCompoundInterestCalculator Scenarios(
        Rate annualInterestRate,
        Rate? annualInflationRate = null,
        Period period = Period.Year,
        decimal contribution = 0m,
        ContributionTiming timing = ContributionTiming.Start,
        decimal randomFraction = 0.25m,
        decimal contributionInflationLinkage = 0m) =>
        new(
            new CompoundInterestOptions
            {
                Period = period,
                AnnualInterestRate = annualInterestRate,
                AnnualInflationRate = annualInflationRate,
                Contribution = contribution,
                ContributionTiming = timing,
                ContributionInflationLinkage = contributionInflationLinkage,
            },
            new StubRandomSource(randomFraction),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });
}
