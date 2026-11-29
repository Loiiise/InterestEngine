namespace InterestEngine.Core;

/// <summary>
/// Whole powers and roots in decimal, for the conversions and formulas that compound a rate. Working in decimal keeps
/// the precision money needs, where <see cref="Math.Pow"/> would round to a double's 15 digits.
/// </summary>
public static class DecimalPower
{
    // Newton's method doubles the number of correct digits every step, so from a double's 15 digits it reaches
    // decimal's precision in two or three steps; the rest is a safety margin for a root that flips in its last digit.
    private const int MaximumRootSteps = 10;

    /// <summary>Raises a value to a whole power of 0 or more by repeated squaring.</summary>
    /// <param name="value">The value to raise.</param>
    /// <param name="exponent">The power, 0 or more; 0 gives 1.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="exponent"/> is negative.</exception>
    public static decimal Of(decimal value, int exponent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);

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

    /// <summary>
    /// The positive root of a positive value, by Newton's method in decimal: the value that, raised to
    /// <paramref name="degree"/>, gives <paramref name="value"/>. The twelfth root of 1 + an annual rate, minus 1, is the
    /// monthly rate that compounds to it.
    /// </summary>
    /// <param name="value">The value, above 0.</param>
    /// <param name="degree">The degree of the root, at least 1; 1 gives the value itself.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="value"/> is 0 or lower, or <paramref name="degree"/> is less than 1.
    /// </exception>
    public static decimal Root(decimal value, int degree)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        ArgumentOutOfRangeException.ThrowIfLessThan(degree, 1);

        var root = (decimal)Math.Pow((double)value, 1.0 / degree);
        for (var step = 0; step < MaximumRootSteps; step++)
        {
            var next = ((degree - 1) * root + value / Of(root, degree - 1)) / degree;
            if (next == root)
            {
                break;
            }

            root = next;
        }

        return root;
    }
}
