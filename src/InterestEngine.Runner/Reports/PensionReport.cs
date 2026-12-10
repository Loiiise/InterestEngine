using InterestEngine.Core;
using InterestEngine.Pension;

namespace InterestEngine.Runner;

/// <summary>What the pension page shows: the headline figures, and the scenarios and bands behind its charts and table.</summary>
public sealed class PensionReport
{
    /// <summary>What the pension pot holds at the end of a year.</summary>
    public static Figure<PensionPeriodResult> Pot { get; } = new("pot", result => result.ClosingBalance);

    /// <summary>What investing it yourself holds at the end of a year.</summary>
    public static Figure<PensionPeriodResult> Alternative { get; } = new("alternative", result => result.Alternative.ClosingBalance);

    /// <summary>The pension's total net payouts minus the alternative's so far: what the tax treatment is worth.</summary>
    public static Figure<PensionPeriodResult> Advantage { get; } = new("advantage", result => result.Advantage);

    /// <summary>All the payouts after tax so far.</summary>
    public static Figure<PensionPeriodResult> NetPayouts { get; } = new("payouts", result => result.TotalNetPayouts);

    /// <summary>Every figure the report records.</summary>
    public static IReadOnlyList<Figure<PensionPeriodResult>> Figures { get; } = [Pot, Alternative, Advantage, NetPayouts];

    /// <summary>A copy of the settings it was calculated from.</summary>
    public PensionSettings Settings { get; internal init; } = null!;

    /// <summary>The settings it was calculated from, as JSON, to tell whether the results are out of date.</summary>
    public string Snapshot { get; internal init; } = "";

    /// <summary>The scenarios, the example run and the bands.</summary>
    public ScenarioReport<PensionPeriodResult> Scenarios { get; internal init; } = null!;

    /// <summary>
    /// What the pension pot holds when the payouts start: the pot bands at the end of the last year of saving, or what was
    /// saved already when there are no years of saving.
    /// </summary>
    public AmountPercentiles PotAtRetirement =>
        Settings.AccumulationYears == 0
            ? AmountPercentiles.Single(new Amount(Settings.StartingCapital, Settings.StartingCapital), Scenarios.MeasuredBands)
            : Scenarios.At(Pot, Settings.AccumulationYears)
                ?? throw new InvalidOperationException("The last year of saving isn't recorded.");

    /// <summary>The first year's payout before tax, nominal, in the average scenario.</summary>
    public decimal FirstPayout => Scenarios.Average[Settings.AccumulationYears].Payout.Nominal;

    /// <summary>The first year's payout after tax, nominal, in the average scenario.</summary>
    public decimal FirstNetPayout => Scenarios.Average[Settings.AccumulationYears].NetPayout.Nominal;

    /// <summary>What the tax treatment is worth by the end: the pension's net payouts minus the alternative's.</summary>
    public AmountPercentiles FinalAdvantage => Scenarios.AtEnd(Advantage);

    /// <summary>All the tax refunds on what was put in, nominal, in the average scenario.</summary>
    public decimal TotalTaxRefunds => Scenarios.Average[^1].TotalTaxRefunds.Nominal;
}
