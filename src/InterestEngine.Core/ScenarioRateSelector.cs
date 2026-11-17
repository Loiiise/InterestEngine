namespace InterestEngine.Core;

/// <summary>
/// Picks rates the way one scenario does: <see cref="Core.Scenario.Minimum"/> takes the lowest interest and the
/// highest inflation, <see cref="Core.Scenario.Maximum"/> the reverse, <see cref="Core.Scenario.Average"/> the
/// midpoints, and <see cref="Core.Scenario.Random"/> random values within each range that move as its
/// <see cref="Movement"/> describes. A fixed rate is returned as it is.
/// </summary>
public sealed class ScenarioRateSelector : IRateSelector
{
    private readonly IRandomSource _randomSource;

    /// <summary>Creates the selector.</summary>
    /// <param name="scenario">The scenario to follow.</param>
    /// <param name="randomSource">
    /// The random numbers for <see cref="Core.Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
    /// <see langword="null"/>.
    /// </param>
    /// <param name="movement">
    /// How the rates of <see cref="Core.Scenario.Random"/> move from period to period;
    /// <see cref="RateMovement.Default"/> when <see langword="null"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scenario"/> is not a defined value.</exception>
    public ScenarioRateSelector(Scenario scenario, IRandomSource? randomSource = null, RateMovement? movement = null)
    {
        if (!Enum.IsDefined(scenario))
        {
            throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "The scenario is not a defined value.");
        }

        Scenario = scenario;
        Movement = movement ?? RateMovement.Default;
        _randomSource = randomSource ?? new SystemRandomSource();
    }

    /// <summary>The scenario this selector follows.</summary>
    public Scenario Scenario { get; }

    /// <summary>How random rates move from period to period. Only <see cref="Core.Scenario.Random"/> uses it.</summary>
    public RateMovement Movement { get; }

    /// <inheritdoc />
    public IRatePath StartPath(Period period) => Scenario switch
    {
        Scenario.Random when Movement == RateMovement.Independent => new IndependentPath(_randomSource),
        Scenario.Random => throw new NotImplementedException(),
        _ => new ChoicePath(Scenario),
    };

    /// <summary>The choices of the minimum, maximum and average scenarios, which carry nothing over.</summary>
    private sealed class ChoicePath(Scenario scenario) : IRatePath
    {
        public PeriodRates Next(Rate interestRate, Rate inflationRate) => new(
            Choose(interestRate, forMinimum: interestRate.Minimum, forMaximum: interestRate.Maximum),
            Choose(inflationRate, forMinimum: inflationRate.Maximum, forMaximum: inflationRate.Minimum));

        private decimal Choose(Rate rate, decimal forMinimum, decimal forMaximum)
        {
            if (!rate.IsRange)
            {
                return rate.Minimum;
            }

            return scenario switch
            {
                Scenario.Minimum => forMinimum,
                Scenario.Maximum => forMaximum,
                _ => (rate.Minimum + rate.Maximum) / 2m,
            };
        }
    }

    /// <summary>Fresh, independent random values every period, which carry nothing over.</summary>
    private sealed class IndependentPath(IRandomSource randomSource) : IRatePath
    {
        // The interest rate draws first. A fixed rate never consumes a random number.
        public PeriodRates Next(Rate interestRate, Rate inflationRate) => new(Draw(interestRate), Draw(inflationRate));

        private decimal Draw(Rate rate) =>
            rate.IsRange ? rate.Minimum + (rate.Maximum - rate.Minimum) * randomSource.NextFraction() : rate.Minimum;
    }
}
