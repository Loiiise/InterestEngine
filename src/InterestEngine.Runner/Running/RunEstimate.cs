using System.Diagnostics;
using InterestEngine.CompoundInterest;
using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// How long a calculation will take, shown next to the Calculate button, and which notice goes with it: none up to
/// <see cref="QuickLimit"/>, an amber one up to <see cref="LongLimit"/>, and above that a red one that suggests running it
/// on one's own computer.
/// </summary>
/// <remarks>
/// It counts the paths (one with fixed rates, otherwise the three scenarios, plus the random runs when they are included)
/// times the periods times what one period of the engine costs, as measured in the browser compiled ahead of time: 8.5 µs
/// for compound interest (10.6 µs taxed), 9.6 µs for a loan, 17.0 µs for a mortgage and 19.5 µs for a pension. A plan's
/// month costs 8 µs, plus 7 µs per pot, loan or debt, 3 µs per pension and 12 µs per mortgage (of the homes owned and to
/// buy), plus 10 µs when it is taxed: the docs' example comes to the 66 µs measured. The device factor corrects it by how
/// fast this device turned out to be: measured once with a sample (<see cref="MeasureDevice"/>), then by every calculation
/// (<see cref="MeasuredFactor(TimeSpan, TimeSpan)"/>).
/// </remarks>
public static class RunEstimate
{
    /// <summary>The longest calculation without a notice: 15 seconds.</summary>
    public static readonly TimeSpan QuickLimit = TimeSpan.FromSeconds(15);

    /// <summary>The longest calculation with the amber notice: 90 seconds.</summary>
    public static readonly TimeSpan LongLimit = TimeSpan.FromSeconds(90);

    /// <summary>The lowest device factor a measurement gives.</summary>
    public const double LowestFactor = 0.25;

    /// <summary>
    /// The highest device factor a measurement gives. A development build runs the engines in the interpreter, without
    /// optimizations, about a hundred times slower than the published site, and its estimates should fit too.
    /// </summary>
    public const double HighestFactor = 250;

    /// <summary>What one period of <see cref="MeasureDevice"/>'s sample costs, in microseconds, measured like the engines.</summary>
    private const double SampleMicroseconds = 8.5;

    /// <summary>How long a calculation of the settings will take.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="deviceFactor">How much slower this device is than the measurements: 1 unless measured.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deviceFactor"/> isn't above zero.</exception>
    public static TimeSpan For(IEngineSettings settings, double deviceFactor = 1d)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!(deviceFactor > 0d))
        {
            throw new ArgumentOutOfRangeException(nameof(deviceFactor), deviceFactor, "The device factor is not above zero.");
        }

        return Duration((double)Paths(settings) * settings.PeriodsToCalculate() * MicrosecondsPerPeriod(settings) * deviceFactor);
    }

    /// <summary>Which notice goes with an estimate. A limit itself still belongs to the quicker tier.</summary>
    /// <param name="estimate">The estimate.</param>
    public static EstimateTier TierOf(TimeSpan estimate) =>
        estimate <= QuickLimit ? EstimateTier.Quick
        : estimate <= LongLimit ? EstimateTier.Long
        : EstimateTier.TooLong;

    /// <summary>
    /// The device factor a finished calculation shows: how long it took over how long it was estimated to take (with a
    /// factor of 1), kept between <see cref="LowestFactor"/> and <see cref="HighestFactor"/>.
    /// </summary>
    /// <param name="estimated">The estimate with a factor of 1.</param>
    /// <param name="actual">How long it took.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="estimated"/> isn't above zero.</exception>
    public static double MeasuredFactor(TimeSpan estimated, TimeSpan actual)
    {
        if (estimated <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(estimated), estimated, "The estimate is not above zero.");
        }

        return Math.Clamp(actual / estimated, LowestFactor, HighestFactor);
    }

    /// <summary>
    /// The device factor a calculation with random runs shows from its progress, such as one that was cancelled: the time
    /// so far over the estimate (with a factor of 1) of what it did, the three scenarios and the runs done.
    /// </summary>
    /// <typeparam name="TReport">The engine's report.</typeparam>
    /// <param name="settings">The settings being calculated.</param>
    /// <param name="progress">The last progress of the calculation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> or <paramref name="progress"/> is <see langword="null"/>.</exception>
    public static double MeasuredFactor<TReport>(IEngineSettings settings, RunProgress<TReport> progress)
        where TReport : class
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(progress);
        var done = (3d + progress.RunsDone) * settings.PeriodsToCalculate() * MicrosecondsPerPeriod(settings);
        return MeasuredFactor(Duration(done), progress.Elapsed);
    }

    /// <summary>
    /// Measures this device, for the estimates before any calculation of its own has: the random runs of a sample, the
    /// compound interest page's example over ten years, for about <paramref name="duration"/>, against what they cost where
    /// the engines were measured. It takes at least one run, and keeps the thread the whole time.
    /// </summary>
    /// <param name="duration">How long to measure; tens of milliseconds are enough.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="duration"/> isn't above zero.</exception>
    public static double MeasureDevice(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), duration, "The duration is not above zero.");
        }

        var sample = new CompoundInterestSettings { Years = 10 };
        var calculator = new ScenarioCompoundInterestCalculator(
            sample.ToOptions(),
            sample.Scenarios.ToRandomSource(),
            new RandomScenarioOptions { Runs = int.MaxValue });
        var elapsed = Stopwatch.StartNew();
        var periods = 0L;
        foreach (var run in calculator.CalculateRandomRuns(sample.StartingAmount, sample.PeriodsToCalculate()))
        {
            periods += run.Count;
            if (elapsed.Elapsed >= duration)
            {
                break;
            }
        }

        return MeasuredFactor(Duration(periods * SampleMicroseconds), elapsed.Elapsed);
    }

    /// <summary>
    /// The paths a calculation of the settings takes: one with fixed rates, otherwise the three scenarios, plus the random
    /// runs when they are included.
    /// </summary>
    private static int Paths(IEngineSettings settings) =>
        !settings.HasRanges() ? 1
        : settings.Scenarios.IncludeRandomRuns ? settings.Scenarios.Runs + 3
        : 3;

    private static TimeSpan Duration(double microseconds) =>
        TimeSpan.FromTicks((long)Math.Round(microseconds * TimeSpan.TicksPerMicrosecond));

    /// <summary>What one period of the engine costs, in microseconds, as measured in the browser compiled ahead of time.</summary>
    private static double MicrosecondsPerPeriod(IEngineSettings settings) => settings.Engine switch
    {
        EngineKind.CompoundInterest => settings.IsTaxed() ? 10.6 : 8.5,
        EngineKind.Loan => 9.6,
        EngineKind.Mortgage => 17.0,
        EngineKind.Pension => 19.5,
        EngineKind.Plan => settings is PlanSettings plan
            ? MicrosecondsPerPlanMonth(plan)
            : throw new ArgumentException("Settings for the plan must be plan settings.", nameof(settings)),
        _ => throw new ArgumentOutOfRangeException(nameof(settings), settings.Engine, "The engine is not a defined value."),
    };

    /// <summary>
    /// What one month of a plan costs, in microseconds: 8, plus 7 per pot, loan or debt, 3 per pension, 12 per mortgage of
    /// the homes owned and to buy, and 10 when it is taxed.
    /// </summary>
    private static double MicrosecondsPerPlanMonth(PlanSettings plan)
    {
        var pensions = plan.Accounts.Count(account => account is PensionAccountSetting);
        return 8d
            + (7d * (plan.Accounts.Count - pensions))
            + (3d * pensions)
            + (12d * plan.AllMortgages().Count())
            + (plan.IsTaxed() ? 10d : 0d);
    }
}

/// <summary>Which notice goes with a time estimate.</summary>
public enum EstimateTier
{
    /// <summary>Up to <see cref="RunEstimate.QuickLimit"/>: only the estimate.</summary>
    Quick,

    /// <summary>Up to <see cref="RunEstimate.LongLimit"/>: an amber notice that it may take a while.</summary>
    Long,

    /// <summary>Above <see cref="RunEstimate.LongLimit"/>: a red notice that suggests running it on one's own computer.</summary>
    TooLong,
}
