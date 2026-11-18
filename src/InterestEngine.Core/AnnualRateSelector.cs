namespace InterestEngine.Core;

/// <summary>
/// A rate selector for annual rates: it picks each period's annual value the way another rate selector does, and
/// converts it to the rate per period with <see cref="AnnualRates.ToPeriodRate"/>. The interest rate follows
/// <see cref="InterestRateConvention"/>; inflation is always an effective rate.
/// </summary>
/// <remarks>
/// Picking before converting keeps the annual meaning of a range: with 0-10 % a year, <see cref="Scenario.Average"/>
/// earns 5 % a year, and every random rate is uniformly distributed over 0-10 % a year. Converting the bounds first
/// would make the average earn about 4.89 % a year. An engine with this selector takes annual rates everywhere, in its
/// options and in every <see cref="PeriodInput"/>, and reports the rates per period in its results.
/// </remarks>
public sealed class AnnualRateSelector : IRateSelector
{
    private readonly IRateSelector _rateSelector;

    /// <summary>Creates the selector.</summary>
    /// <param name="rateSelector">
    /// Picks each period's annual value from a rate. Leave <see langword="null"/> to accept fixed rates only.
    /// </param>
    /// <param name="interestRateConvention">How the annual interest rate turns into a rate per period.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="interestRateConvention"/> is not a defined value.
    /// </exception>
    public AnnualRateSelector(
        IRateSelector? rateSelector = null,
        AnnualRateConvention interestRateConvention = AnnualRateConvention.Effective)
    {
        if (!Enum.IsDefined(interestRateConvention))
        {
            throw new ArgumentOutOfRangeException(
                nameof(interestRateConvention),
                interestRateConvention,
                "The interest rate convention is not a defined value.");
        }

        _rateSelector = rateSelector ?? FixedRateSelector.Instance;
        InterestRateConvention = interestRateConvention;
    }

    /// <summary>How the annual interest rate turns into a rate per period. Inflation is always effective.</summary>
    public AnnualRateConvention InterestRateConvention { get; }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is not a defined value.</exception>
    public IRatePath StartPath(Period period)
    {
        if (!Enum.IsDefined(period))
        {
            throw new ArgumentOutOfRangeException(nameof(period), period, "The period is not a defined value.");
        }

        return new Path(_rateSelector.StartPath(period), period, InterestRateConvention);
    }

    /// <summary>Converts every pair of annual rates that the path of the other rate selector picks.</summary>
    private sealed class Path(IRatePath annualPath, Period period, AnnualRateConvention interestRateConvention)
        : IRatePath
    {
        // The other path picks first, so a rate it rejects leaves both paths as they were.
        public PeriodRates Next(Rate interestRate, Rate inflationRate)
        {
            var (annualInterestRate, annualInflationRate) = annualPath.Next(interestRate, inflationRate);
            return new PeriodRates(
                AnnualRates.ToPeriodRate(annualInterestRate, period, interestRateConvention),
                AnnualRates.ToPeriodRate(annualInflationRate, period, AnnualRateConvention.Effective));
        }
    }
}
