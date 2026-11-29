namespace InterestEngine.Core;

/// <summary>Converts annual rates to rates per <see cref="Period"/>.</summary>
public static class AnnualRates
{
    /// <summary>Converts an annual rate to the rate per period.</summary>
    /// <param name="annualRate">The annual rate as a fraction, e.g. <c>0.05m</c> for 5 %.</param>
    /// <param name="period">The period to convert to.</param>
    /// <param name="convention">How the annual rate relates to the rate per period.</param>
    /// <returns>
    /// The rate per period: the annual rate itself for <see cref="Period.Year"/>; for <see cref="Period.Month"/>
    /// (1 + annual)^(1/12) - 1 when <see cref="AnnualRateConvention.Effective"/> and annual / 12 when
    /// <see cref="AnnualRateConvention.Nominal"/>. The root is calculated in decimal, so it keeps decimal's precision.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="annualRate"/> is -100 % or lower, or <paramref name="period"/> or <paramref name="convention"/>
    /// is not a defined value.
    /// </exception>
    public static decimal ToPeriodRate(decimal annualRate, Period period, AnnualRateConvention convention)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(annualRate, -1m);
        if (!Enum.IsDefined(convention))
        {
            throw new ArgumentOutOfRangeException(
                nameof(convention),
                convention,
                "The convention is not a defined value.");
        }

        var periodsPerYear = period.PeriodsPerYear();
        if (periodsPerYear == 1)
        {
            return annualRate;
        }

        return convention == AnnualRateConvention.Nominal
            ? annualRate / periodsPerYear
            : DecimalPower.Root(1m + annualRate, periodsPerYear) - 1m;
    }
}
