namespace InterestEngine.Core;

/// <summary>
/// Picks rates the way one scenario does: <see cref="Core.Scenario.Minimum"/> takes the lowest interest and the
/// highest inflation, <see cref="Core.Scenario.Maximum"/> the reverse, <see cref="Core.Scenario.Average"/> the
/// midpoints, and <see cref="Core.Scenario.Random"/> random values within each range that move as its
/// <see cref="Movement"/> describes. A fixed rate is returned as it is.
/// </summary>
/// <remarks>
/// Every path of <see cref="Core.Scenario.Random"/> draws from a source of its own, split off the selector's random
/// source when the path starts (<see cref="IRandomSource.Split"/>). So the paths of separate calculations, such as the
/// random runs of a <see cref="ScenarioInterestEngine{TResult}"/>, never share their numbers.
/// </remarks>
public sealed class ScenarioRateSelector : IRateSelector
{
    private readonly IRandomSource _randomSource;

    /// <summary>Creates the selector.</summary>
    /// <param name="scenario">The scenario to follow.</param>
    /// <param name="randomSource">
    /// The random numbers for <see cref="Core.Scenario.Random"/>: every path draws from a source split off it. An
    /// unseeded <see cref="SystemRandomSource"/> when <see langword="null"/>.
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
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is not a defined value.</exception>
    public IRatePath StartPath(Period period)
    {
        if (!Enum.IsDefined(period))
        {
            throw new ArgumentOutOfRangeException(nameof(period), period, "The period is not a defined value.");
        }

        // A random path draws from a source of its own, so separate calculations don't share their numbers.
        return Scenario switch
        {
            Scenario.Random when Movement == RateMovement.Independent => new IndependentPath(_randomSource.Split()),
            Scenario.Random => new MovingPath(_randomSource.Split(), Movement, period),
            _ => new ChoicePath(Scenario),
        };
    }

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

    /// <summary>
    /// Random rates that move together and change slowly. Each rate has a hidden position: a standard normal value,
    /// with 0 in the middle of its range. Every period both positions keep part of themselves and take in a fresh
    /// shock, which the interest rate shares with inflation. The normal distribution of a position tells where in its
    /// range the rate lies, so each period's rate stays uniformly distributed over the range.
    /// </summary>
    private sealed class MovingPath : IRatePath
    {
        // A fraction of exactly 0 or 1 would be an infinite shock, so fractions stay this far inside.
        private const double Margin = 1.0 / (1L << 53);

        private readonly IRandomSource _randomSource;
        private readonly double _correlation;
        private readonly double _ownShare;
        private readonly double _persistence;
        private readonly double _freshShare;
        private double _interest;
        private double _inflation;
        private bool _started;

        public MovingPath(IRandomSource randomSource, RateMovement movement, Period period)
        {
            _randomSource = randomSource;
            _correlation = (double)movement.Correlation;
            _ownShare = Math.Sqrt(1 - _correlation * _correlation);

            // The persistence is per year: a monthly path keeps the twelfth root of it every month. StartPath rejects
            // undefined periods.
            _persistence = Math.Pow((double)movement.Persistence, 1.0 / period.PeriodsPerYear());
            _freshShare = Math.Sqrt(1 - _persistence * _persistence);
        }

        public PeriodRates Next(Rate interestRate, Rate inflationRate)
        {
            // Both shocks are drawn every period, also for a fixed rate, so the positions keep moving underneath it.
            var interestShock = DrawShock();
            var inflationShock = DrawShock();
            var sharedShock = _correlation * inflationShock + _ownShare * interestShock;

            if (_started)
            {
                _inflation = _persistence * _inflation + _freshShare * inflationShock;
                _interest = _persistence * _interest + _freshShare * sharedShock;
            }
            else
            {
                // The first period may start anywhere in the ranges, like a fresh draw.
                _inflation = inflationShock;
                _interest = sharedShock;
                _started = true;
            }

            return new PeriodRates(Place(interestRate, _interest), Place(inflationRate, _inflation));
        }

        private double DrawShock() =>
            StandardNormal.InverseCdf(Math.Clamp((double)_randomSource.NextFraction(), Margin, 1 - Margin));

        private static decimal Place(Rate rate, double position) =>
            rate.IsRange
                ? rate.Minimum + (rate.Maximum - rate.Minimum) * (decimal)StandardNormal.Cdf(position)
                : rate.Minimum;
    }
}
