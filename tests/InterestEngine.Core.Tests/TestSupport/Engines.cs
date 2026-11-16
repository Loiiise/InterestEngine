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

    /// <summary>A scenario engine whose random scenario always draws <paramref name="randomFraction"/>.</summary>
    public static ScenarioInterestEngine Scenarios(
        Rate interestRate,
        Rate? inflationRate = null,
        decimal randomFraction = 0.25m) =>
        new(
            new InterestEngineOptions { Period = Period.Year, InterestRate = interestRate, InflationRate = inflationRate },
            new StubRandomSource(randomFraction));
}
