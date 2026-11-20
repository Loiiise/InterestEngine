namespace InterestEngine.Pension.Tests.TestSupport;

/// <summary>Shorthands for the options and calculators the tests use.</summary>
internal static class Pensions
{
    public static PensionOptions Options(
        decimal annualInterestRate,
        int accumulationYears,
        int payoutYears,
        decimal contribution = 0m,
        decimal annualContributionIncrease = 0m,
        decimal? annualInflationRate = null,
        decimal contributionInflationLinkage = 0m) =>
        new()
        {
            AnnualInterestRate = Rate.Fixed(annualInterestRate),
            AnnualInflationRate = annualInflationRate is { } inflation ? Rate.Fixed(inflation) : null,
            AccumulationYears = accumulationYears,
            PayoutYears = payoutYears,
            Contribution = contribution,
            AnnualContributionIncrease = annualContributionIncrease,
            ContributionInflationLinkage = contributionInflationLinkage,
        };

    public static PensionCalculator Calculator(
        decimal annualInterestRate,
        int accumulationYears,
        int payoutYears,
        decimal contribution = 0m,
        decimal annualContributionIncrease = 0m,
        decimal? annualInflationRate = null,
        decimal contributionInflationLinkage = 0m) =>
        new(Options(
            annualInterestRate,
            accumulationYears,
            payoutYears,
            contribution,
            annualContributionIncrease,
            annualInflationRate,
            contributionInflationLinkage));

    /// <summary>
    /// A scenario calculator with a single, independent random run that draws <paramref name="randomFractions"/> in
    /// order and then keeps repeating the last one; always 0.25 when none are given.
    /// </summary>
    public static ScenarioPensionCalculator Scenarios(PensionOptions options, params decimal[] randomFractions) =>
        new(
            options,
            new StubRandomSource(randomFractions.Length > 0 ? randomFractions : [0.25m]),
            new RandomScenarioOptions { Runs = 1, Movement = RateMovement.Independent });

    /// <summary>
    /// The pension pot of a result in the shape of the alternative, so the two routes compare as equals: the figures of
    /// the result, with its contributions and payouts, gross and net. The pension pot pays no capital tax.
    /// </summary>
    public static PotPeriodResult PensionPot(PensionPeriodResult result) =>
        new(result)
        {
            Contribution = result.Contribution,
            Payout = result.Payout,
            TotalContributions = result.TotalContributions,
            TotalPayouts = result.TotalPayouts,
            NetPayout = result.NetPayout,
            TotalNetPayouts = result.TotalNetPayouts,
        };
}
