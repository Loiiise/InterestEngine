namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>
/// The standard normal distribution in decimal, from series that converge slowly but surely: deliberately calculated
/// differently from the engine, which uses double-precision approximations. Accurate to about 20 digits for |z| ≤ 6.
/// </summary>
internal static class Normal
{
    private const decimal SquareRootOfTwo = 1.4142135623730950488016887242m;
    private const decimal TwoOverSquareRootOfPi = 1.1283791670955125738961589031m;

    /// <summary>The probability that a standard normal value is at most <paramref name="z"/>.</summary>
    public static decimal Cdf(decimal z) => 0.5m + 0.5m * Erf(z / SquareRootOfTwo);

    /// <summary>The value at which <see cref="Cdf"/> reaches <paramref name="probability"/>, found by bisection.</summary>
    public static decimal InverseCdf(decimal probability)
    {
        var low = -8m;
        var high = 8m;
        for (var step = 0; step < 100; step++)
        {
            var middle = (low + high) / 2m;
            if (Cdf(middle) < probability)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return (low + high) / 2m;
    }

    /// <summary>
    /// erf(x) = 2 / √π · e^(-x²) · Σ 2ⁿ x^(2n + 1) / (1 · 3 · … · (2n + 1)). Every term has the sign of x, so nothing
    /// cancels out.
    /// </summary>
    private static decimal Erf(decimal x)
    {
        var square = x * x;
        var term = x;
        var sum = x;
        for (var n = 1; term != 0m; n++)
        {
            term *= 2m * square / (2 * n + 1);
            sum += term;
        }

        return TwoOverSquareRootOfPi * sum / Exp(square);
    }

    /// <summary>e^y for y ≥ 0, by its Taylor series.</summary>
    private static decimal Exp(decimal y)
    {
        var term = 1m;
        var sum = 1m;
        for (var k = 1; term != 0m; k++)
        {
            term *= y / k;
            sum += term;
        }

        return sum;
    }
}
