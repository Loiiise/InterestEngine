using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// Calculates the four scenarios with a <see cref="PlanCalculator"/> each: <see cref="Scenario.Minimum"/>,
/// <see cref="Scenario.Maximum"/> and <see cref="Scenario.Average"/> once, and <see cref="Scenario.Random"/> once per
/// random run. Use it when a rate is a range.
/// </summary>
/// <remarks>
/// A scenario places the rate range of every account at the same position. <see cref="Scenario.Minimum"/> puts every rate
/// at its minimum and the inflation at its maximum, so pots earn the least and loans cost the least;
/// <see cref="Scenario.Maximum"/> does the reverse, and <see cref="Scenario.Average"/> puts every rate in the middle. The
/// scenarios are about the rates, not about the outcome: a plan's bad and good cases come from the percentiles of the
/// random runs. In every random run all accounts share the inflation, and their rates move together.
/// </remarks>
/// <param name="options">The plan.</param>
/// <param name="randomSource">
/// The random numbers for <see cref="Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
/// <see langword="null"/>.
/// </param>
/// <param name="randomOptions">
/// How to calculate <see cref="Scenario.Random"/>: the number of runs and how the rates move; the defaults of
/// <see cref="RandomScenarioOptions"/> when <see langword="null"/>.
/// </param>
public sealed class ScenarioPlanCalculator(
    PlanOptions options,
    IRandomSource? randomSource = null,
    RandomScenarioOptions? randomOptions = null)
    : ScenarioInterestEngine<PlanPeriodResult>(
        selector => new PlanCalculator(options, selector),
        randomSource,
        randomOptions);
