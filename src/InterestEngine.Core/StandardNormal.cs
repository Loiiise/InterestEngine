namespace InterestEngine.Core;

/// <summary>
/// The standard normal distribution in double precision. It shapes random numbers, never money, so double is precise
/// enough.
/// </summary>
/// <remarks>
/// The moving rate paths of <see cref="ScenarioRateSelector"/> place a hidden standard normal position in a range with
/// <see cref="Cdf"/>. It is public so that what estimates a <see cref="RateMovement"/> from history can turn rates back
/// into positions with <see cref="InverseCdf"/>, the same way.
/// </remarks>
public static class StandardNormal
{
    /// <summary>
    /// The probability that a standard normal value is at most <paramref name="z"/>: Hart's algorithm as given by
    /// G. West, "Better approximations to cumulative normal functions" (2005), accurate to double precision.
    /// </summary>
    /// <param name="z">Any finite value.</param>
    public static double Cdf(double z)
    {
        var absolute = Math.Abs(z);
        double tail;
        if (absolute > 37)
        {
            tail = 0;
        }
        else
        {
            var exponential = Math.Exp(-absolute * absolute / 2);
            if (absolute < 7.07106781186547)
            {
                var numerator = 3.52624965998911E-02 * absolute + 0.700383064443688;
                numerator = numerator * absolute + 6.37396220353165;
                numerator = numerator * absolute + 33.912866078383;
                numerator = numerator * absolute + 112.079291497871;
                numerator = numerator * absolute + 221.213596169931;
                numerator = numerator * absolute + 220.206867912376;
                var denominator = 8.83883476483184E-02 * absolute + 1.75566716318264;
                denominator = denominator * absolute + 16.064177579207;
                denominator = denominator * absolute + 86.7807322029461;
                denominator = denominator * absolute + 296.564248779674;
                denominator = denominator * absolute + 637.333633378831;
                denominator = denominator * absolute + 793.826512519948;
                denominator = denominator * absolute + 440.413735824752;
                tail = exponential * numerator / denominator;
            }
            else
            {
                var fraction = absolute + 0.65;
                fraction = absolute + 4 / fraction;
                fraction = absolute + 3 / fraction;
                fraction = absolute + 2 / fraction;
                fraction = absolute + 1 / fraction;
                tail = exponential / fraction / 2.506628274631;
            }
        }

        return z > 0 ? 1 - tail : tail;
    }

    /// <summary>
    /// The value at which <see cref="Cdf"/> reaches <paramref name="probability"/>: Wichura's algorithm AS 241
    /// (PPND16), accurate to about 1 part in 10^16.
    /// </summary>
    /// <param name="probability">A probability greater than 0 and less than 1.</param>
    public static double InverseCdf(double probability)
    {
        var q = probability - 0.5;
        if (Math.Abs(q) <= 0.425)
        {
            var r = 0.180625 - q * q;
            return q
                * (((((((2509.0809287301226727 * r + 33430.575583588128105) * r + 67265.770927008700853) * r
                    + 45921.953931549871457) * r + 13731.693765509461125) * r + 1971.5909503065514427) * r
                    + 133.14166789178437745) * r + 3.387132872796366608)
                / (((((((5226.495278852545925 * r + 28729.085735721942674) * r + 39307.89580009271061) * r
                    + 21213.794301586595867) * r + 5394.1960214247511077) * r + 687.1870074920579083) * r
                    + 42.313330701600911252) * r + 1);
        }

        var tail = Math.Sqrt(-Math.Log(q < 0 ? probability : 1 - probability));
        double value;
        if (tail <= 5)
        {
            tail -= 1.6;
            value = (((((((7.7454501427834140764e-4 * tail + 0.0227238449892691845833) * tail
                        + 0.24178072517745061177) * tail + 1.27045825245236838258) * tail
                        + 3.64784832476320460504) * tail + 5.7694972214606914055) * tail
                        + 4.6303378461565452959) * tail + 1.42343711074968357734)
                / (((((((1.05075007164441684324e-9 * tail + 5.475938084995344946e-4) * tail
                        + 0.0151986665636164571966) * tail + 0.14810397642748007459) * tail
                        + 0.68976733498510000455) * tail + 1.6763848301838038494) * tail
                        + 2.05319162663775882187) * tail + 1);
        }
        else
        {
            tail -= 5;
            value = (((((((2.01033439929228813265e-7 * tail + 2.71155556874348757815e-5) * tail
                        + 0.0012426609473880784386) * tail + 0.026532189526576123093) * tail
                        + 0.29656057182850489123) * tail + 1.7848265399172913358) * tail
                        + 5.4637849111641143699) * tail + 6.6579046435011037772)
                / (((((((2.04426310338993978564e-15 * tail + 1.4215117583164458887e-7) * tail
                        + 1.8463183175100546818e-5) * tail + 7.868691311456132591e-4) * tail
                        + 0.0148753612908506148525) * tail + 0.13692988092273580531) * tail
                        + 0.59983220655588793769) * tail + 1);
        }

        return q < 0 ? -value : value;
    }
}
