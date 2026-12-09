using System.Text.Json.Serialization;
using InterestEngine.Core;

namespace InterestEngine.Runner;

/// <summary>
/// A rate per year as a page edits it: the essentials ask for the <see cref="Expected"/> rate and the advanced settings
/// for its <see cref="Variation"/>, which together make the engine's range (5 % ± 3 percentage points is 2–8 %). It stores
/// the range itself, so a range that isn't symmetric loses nothing.
/// </summary>
/// <remarks>Rates are fractions: 0.05 is 5 %. A page shows them as percentages.</remarks>
public sealed class RateSetting
{
    /// <summary>The highest rate a page accepts: 100 % a year. Anything above it is almost surely a typing error.</summary>
    public const decimal Highest = 1m;

    /// <summary>The lowest rate of the range.</summary>
    public decimal Minimum { get; set; }

    /// <summary>The highest rate of the range; equal to <see cref="Minimum"/> for a fixed rate.</summary>
    public decimal Maximum { get; set; }

    /// <summary>
    /// The middle of the range: the expected rate. Setting it moves the whole range and keeps the variation.
    /// </summary>
    [JsonIgnore]
    public decimal Expected
    {
        get => (Minimum + Maximum) / 2m;
        set
        {
            var variation = Variation;
            Minimum = value - variation;
            Maximum = value + variation;
        }
    }

    /// <summary>
    /// How far the range reaches on either side of the expected rate: 0.03 is ± 3 percentage points. Setting it keeps
    /// the expected rate, and 0 makes the rate fixed.
    /// </summary>
    [JsonIgnore]
    public decimal Variation
    {
        get => (Maximum - Minimum) / 2m;
        set
        {
            var expected = Expected;
            Minimum = expected - value;
            Maximum = expected + value;
        }
    }

    /// <summary>Whether the rate is fixed: the lowest and the highest rate are the same.</summary>
    [JsonIgnore]
    public bool IsFixed => Minimum == Maximum;

    /// <summary>The engine's rate: <see cref="Rate.Fixed"/> when the rate is fixed, <see cref="Rate.Range"/> otherwise.</summary>
    /// <exception cref="ArgumentException">The rate breaks a rule of <see cref="Rate"/>; <see cref="Check"/> reports it first.</exception>
    public Rate ToRate() => IsFixed ? Rate.Fixed(Minimum) : Rate.Range(Minimum, Maximum);

    /// <summary>
    /// Checks the rate. It reports the whole rate, under <paramref name="field"/>: the lowest rate must be above −100 %,
    /// the highest at most <see cref="Highest"/>, and the highest at least the lowest.
    /// </summary>
    /// <param name="field">The path of the rate in its settings, such as <c>Return</c>.</param>
    /// <param name="limits">Whether to check <see cref="Highest"/>, a limit against typing errors; see <see cref="IEngineSettings.Check"/>.</param>
    public IReadOnlyList<SettingsIssue> Check(string field, bool limits = true)
    {
        if (!limits)
        {
            throw new NotImplementedException();
        }

        var issues = new List<SettingsIssue>();
        Checks.Above(issues, field, Minimum, -1m);
        Checks.AtMost(issues, field, Maximum, Highest);
        if (Maximum < Minimum)
        {
            issues.Add(new SettingsIssue(field, IssueKind.MaximumBelowMinimum));
        }

        return issues;
    }
}
