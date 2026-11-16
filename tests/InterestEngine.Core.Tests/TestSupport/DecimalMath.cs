namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>Arithmetic for the test oracles, deliberately calculated differently from the engine.</summary>
internal static class DecimalMath
{
    /// <summary>Raises <paramref name="value"/> to an integer power by repeated squaring.</summary>
    public static decimal Pow(decimal value, int exponent)
    {
        if (exponent < 0)
        {
            return 1m / Pow(value, -exponent);
        }

        var result = 1m;
        var factor = value;
        while (exponent > 0)
        {
            if ((exponent & 1) == 1)
            {
                result *= factor;
            }

            exponent >>= 1;
            if (exponent > 0)
            {
                factor *= factor;
            }
        }

        return result;
    }
}
