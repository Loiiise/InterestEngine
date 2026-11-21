using InterestEngine.Core;

namespace InterestEngine.Loan;

/// <summary>
/// Calculates the four scenarios with a <see cref="LoanCalculator"/> each: <see cref="Scenario.Minimum"/>,
/// <see cref="Scenario.Maximum"/> and <see cref="Scenario.Average"/> once, and <see cref="Scenario.Random"/> once per
/// random run. Use it when the interest rate or the inflation is a range; each scenario picks from the annual ranges.
/// </summary>
/// <param name="options">The configuration.</param>
/// <param name="randomSource">
/// The random numbers for <see cref="Scenario.Random"/>; an unseeded <see cref="SystemRandomSource"/> when
/// <see langword="null"/>.
/// </param>
/// <param name="randomOptions">
/// How to calculate <see cref="Scenario.Random"/>: the number of runs and how the rates move; the defaults of
/// <see cref="RandomScenarioOptions"/> when <see langword="null"/>.
/// </param>
public sealed class ScenarioLoanCalculator(
    LoanOptions options,
    IRandomSource? randomSource = null,
    RandomScenarioOptions? randomOptions = null)
    : ScenarioInterestEngine<LoanPeriodResult>(
        selector => new LoanCalculator(options, selector),
        randomSource,
        randomOptions);
