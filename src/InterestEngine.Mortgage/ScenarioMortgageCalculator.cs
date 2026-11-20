using InterestEngine.Core;

namespace InterestEngine.Mortgage;

/// <summary>
/// Calculates the four scenarios with a <see cref="MortgageCalculator"/> each: <see cref="Scenario.Minimum"/>,
/// <see cref="Scenario.Maximum"/> and <see cref="Scenario.Average"/> once, and <see cref="Scenario.Random"/> once per
/// random run. Use it when the follow-up rate or the inflation is a range; each scenario picks from the annual ranges.
/// </summary>
/// <remarks>
/// <see cref="Scenario.Minimum"/> takes the lowest follow-up rate and the highest inflation: the cheapest mortgage, in
/// nominal and in real terms. <see cref="Scenario.Maximum"/> takes the reverse: the most expensive one. Under a
/// <see cref="MortgageOptions.Taxation"/> that order holds for the payments, but not always for the net payments, as the
/// incomes, the home value and the tax amounts follow the inflation of each scenario.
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
public sealed class ScenarioMortgageCalculator(
    MortgageOptions options,
    IRandomSource? randomSource = null,
    RandomScenarioOptions? randomOptions = null)
    : ScenarioInterestEngine<MortgagePeriodResult>(
        selector => new MortgageCalculator(options, selector),
        randomSource,
        randomOptions);
