using InterestEngine.CompoundInterest;

namespace InterestEngine.Runner;

/// <summary>What the compound interest page shows: the headline figures, and the scenarios and bands behind its chart and table.</summary>
public sealed class CompoundInterestReport
{
    /// <summary>The balance at the end of a period.</summary>
    public static Figure<CompoundInterestPeriodResult> Balance { get; } = new("balance", result => result.ClosingBalance);

    /// <summary>All the interest so far.</summary>
    public static Figure<CompoundInterestPeriodResult> Interest { get; } = new("interest", result => result.TotalInterest);

    /// <summary>All that was added so far, the starting amount not included.</summary>
    public static Figure<CompoundInterestPeriodResult> Contributions { get; } =
        new("contributions", result => result.TotalAdjustments);

    /// <summary>Every figure the report records.</summary>
    public static IReadOnlyList<Figure<CompoundInterestPeriodResult>> Figures { get; } = [Balance, Interest, Contributions];

    /// <summary>A copy of the settings it was calculated from.</summary>
    public CompoundInterestSettings Settings { get; internal init; } = null!;

    /// <summary>
    /// The settings it was calculated from, as JSON (<see cref="RunnerJson.Serialize{TSettings}"/>). A page compares it with
    /// the current settings to tell whether the results are out of date.
    /// </summary>
    public string Snapshot { get; internal init; } = "";

    /// <summary>The scenarios, the example run and the bands.</summary>
    public ScenarioReport<CompoundInterestPeriodResult> Scenarios { get; internal init; } = null!;

    /// <summary>The balance at the end ("after 30 years you'd most likely have …").</summary>
    public AmountPercentiles FinalBalance => throw new NotImplementedException();

    /// <summary>All the interest earned by the end.</summary>
    public AmountPercentiles InterestEarned => throw new NotImplementedException();

    /// <summary>All that was added by the end; a page adds the starting amount for "you put in".</summary>
    public AmountPercentiles TotalContributions => throw new NotImplementedException();
}
