namespace InterestEngine.Core;

/// <summary>Converts annual rates to rates per <see cref="Period"/>.</summary>
public static class AnnualRates
{
    // Newton's method doubles the number of correct digits every step, so from a double's 15 digits it reaches
    // decimal's precision in two or three steps; the rest is a safety margin for a root that flips in its last digit.
    private const int MaximumRootSteps = 10;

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
            : Root(1m + annualRate, periodsPerYear) - 1m;
    }

    /// <summary>The positive root of a positive value, by Newton's method in decimal.</summary>
    private static decimal Root(decimal value, int degree)
    {
        var root = (decimal)Math.Pow((double)value, 1.0 / degree);
        for (var step = 0; step < MaximumRootSteps; step++)
        {
            var next = ((degree - 1) * root + value / Power(root, degree - 1)) / degree;
            if (next == root)
            {
                break;
            }

            root = next;
        }

        return root;
    }

    /// <summary>Raises a value to a positive whole power by repeated squaring.</summary>
    private static decimal Power(decimal value, int exponent)
    {
        var result = 1m;
        for (var factor = value; exponent > 0; exponent >>= 1)
        {
            if ((exponent & 1) == 1)
            {
                result *= factor;
            }

            if (exponent > 1)
            {
                factor *= factor;
            }
        }

        return result;
    }
}
