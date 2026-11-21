namespace InterestEngine.Core;

/// <summary>Whole powers in decimal, for the conversions and formulas that compound a rate.</summary>
internal static class DecimalPower
{
    /// <summary>Raises a value to a whole power of 0 or more by repeated squaring.</summary>
    /// <param name="value">The value to raise.</param>
    /// <param name="exponent">The power, 0 or more; 0 gives 1.</param>
    public static decimal Of(decimal value, int exponent)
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
