using InterestEngine.Core;

namespace InterestEngine.Pension;

/// <summary>
/// Calculates the four scenarios with a <see cref="PensionCalculator"/> each: <see cref="Scenario.Minimum"/>,
/// <see cref="Scenario.Maximum"/> and <see cref="Scenario.Average"/> once, and <see cref="Scenario.Random"/> once per
/// random run. Use it when the return or the inflation is a range; each scenario picks from the annual ranges.
/// </summary>
/// <remarks>
/// <see cref="Scenario.Minimum"/> takes the lowest return and the highest inflation: the smallest pot and payouts, in
/// nominal and in real terms. <see cref="Scenario.Maximum"/> takes the reverse: the largest. Contributions linked to
/// inflation rise the most in the minimum and the least in the maximum, though, so with them the nominal order can flip;
/// the real order holds. Under a <see cref="PensionOptions.Taxation"/> that holds for the pension pot, but not always for
/// the alternative or the figures after tax, as the incomes and the tax amounts follow the inflation of each scenario. In
/// every scenario, and in every random run, the pension and the alternative share the rates.
/// </remarks>
/// <param name="options">The configuration.</param>
/// <param name="randomSource">
/// The random numbers for <see cref="Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
/// <see langword="null"/>.
/// </param>
/// <param name="randomOptions">
/// How to calculate <see cref="Scenario.Random"/>: the number of runs and how the rates move; the defaults of
/// <see cref="RandomScenarioOptions"/> when <see langword="null"/>.
/// </param>
public sealed class ScenarioPensionCalculator(
    PensionOptions options,
    IRandomSource? randomSource = null,
    RandomScenarioOptions? randomOptions = null)
    : ScenarioInterestEngine<PensionPeriodResult>(
        selector => new PensionCalculator(options, selector),
        randomSource,
        randomOptions);
