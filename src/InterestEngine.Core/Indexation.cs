namespace InterestEngine.Core;

/// <summary>
/// How an amount changes from year to year: at the start of every year after the first it is multiplied by
/// <see cref="Factor"/>, which is 1 + <see cref="AnnualIncrease"/> times 1 + <see cref="InflationLinkage"/> × the
/// inflation of the year before.
/// </summary>
/// <remarks>
/// It is the rule a contribution linked to inflation follows, as a value of its own, so other amounts can follow it too:
/// an income, a home value, or the brackets and allowances of a tax. The inflation of the year before is the one the
/// calculation itself had, as <see cref="PeriodContext.PreviousYearInflationRate"/> gives it, so every scenario and every
/// random run indexes its own way. <c>default</c> is <see cref="None"/>.
/// </remarks>
public readonly record struct Indexation
{
    private readonly decimal _annualIncrease;
    private readonly decimal _inflationLinkage;

    /// <summary>An amount that never changes.</summary>
    public static Indexation None => default;

    /// <summary>An amount that follows inflation in full, so it keeps its purchasing power from year to year.</summary>
    public static Indexation Inflation => new() { InflationLinkage = 1m };

    /// <summary>
    /// How much the amount grows every year, as a fraction: <c>0.02m</c> raises it by 2 % at the start of every year
    /// after the first, compounding. It must be greater than -100 %; 0 (the default) adds nothing. It multiplies with the
    /// rise from <see cref="InflationLinkage"/>, so with full linkage it is growth in real terms.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is -100 % or lower.</exception>
    public decimal AnnualIncrease
    {
        get => _annualIncrease;
        init
        {
            if (value <= -1m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(AnnualIncrease),
                    value,
                    "The annual increase is -100 % or lower.");
            }

            _annualIncrease = value;
        }
    }

    /// <summary>
    /// How strongly the amount follows inflation, from 0 to 1: at the start of every year after the first it rises by
    /// this share of the inflation of the year before, and falls by it after deflation. At 0 (the default) it ignores
    /// inflation; at 1 it follows inflation in full.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not between 0 and 1.</exception>
    public decimal InflationLinkage
    {
        get => _inflationLinkage;
        init
        {
            if (value is < 0m or > 1m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(InflationLinkage),
                    value,
                    "The inflation linkage is not between 0 and 1.");
            }

            _inflationLinkage = value;
        }
    }

    /// <summary>
    /// The factor an amount is multiplied by at the start of a year: (1 + <see cref="AnnualIncrease"/>) × (1 +
    /// <see cref="InflationLinkage"/> × <paramref name="previousYearInflationRate"/>).
    /// </summary>
    /// <param name="previousYearInflationRate">
    /// The inflation of the year before, as <see cref="PeriodContext.PreviousYearInflationRate"/> gives it.
    /// </param>
    public decimal Factor(decimal previousYearInflationRate) =>
        (1m + AnnualIncrease) * (1m + InflationLinkage * previousYearInflationRate);
}
