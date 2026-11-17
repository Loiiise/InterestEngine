namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>Shorthands for the options and engines the tests use.</summary>
internal static class Engines
{
    public static InterestEngineOptions Options(
        decimal interestRate,
        decimal? inflationRate = null,
        Period period = Period.Year) =>
        new()
        {
            Period = period,
            InterestRate = Rate.Fixed(interestRate),
            InflationRate = inflationRate is { } inflation ? Rate.Fixed(inflation) : null,
        };

    public static StandardInterestEngine Standard(
        decimal interestRate,
        decimal? inflationRate = null,
        Period period = Period.Year) =>
        new(Options(interestRate, inflationRate, period));

    /// <summary>
    /// Calculates the random scenario <paramref name="runs"/> times, with independent rates: every random fraction
    /// lands straight on its range, so the tests can work out what a stub source gives. MovingRatesTests covers the
    /// other movements.
    /// </summary>
    public static RandomScenarioOptions Runs(int runs) => new() { Runs = runs, Movement = RateMovement.Independent };

    /// <summary>
    /// Calculates the random scenario once, with independent rates. Every test uses it unless it is about the number
    /// of runs, so the suite stays fast.
    /// </summary>
    public static RandomScenarioOptions SingleRun { get; } = Runs(1);

    /// <summary>
    /// A scenario engine with a single, independent random run that always draws <paramref name="randomFraction"/>.
    /// </summary>
    public static ScenarioInterestEngine Scenarios(
        Rate interestRate,
        Rate? inflationRate = null,
        decimal randomFraction = 0.25m) =>
        new(
            new InterestEngineOptions { Period = Period.Year, InterestRate = interestRate, InflationRate = inflationRate },
            new StubRandomSource(randomFraction),
            SingleRun);
}
