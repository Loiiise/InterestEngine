namespace InterestEngine.Pension.Tests.TestSupport;

/// <summary>Expected outcomes worked out without going year by year like the calculator does.</summary>
internal static class PensionOracle
{
    /// <summary>
    /// What the pot holds at the pension date: the starting amount compounded over the accumulation years, plus a
    /// contribution at the start of every one of them that grows by g a year (a growing annuity due):
    /// P(1 + i)^n + C(1 + i)((1 + i)^n - (1 + g)^n) / (i - g), or P(1 + i)^n + nC(1 + i)^n when i = g.
    /// </summary>
    public static decimal PotAtPensionDate(
        decimal startingAmount,
        decimal contribution,
        decimal growth,
        decimal rate,
        int years)
    {
        var compounded = DecimalMath.Pow(1m + rate, years);
        var contributions = rate == growth
            ? years * contribution * compounded
            : contribution * (1m + rate) * (compounded - DecimalMath.Pow(1m + growth, years)) / (rate - growth);
        return startingAmount * compounded + contributions;
    }

    /// <summary>
    /// What a pot still holds after <paramref name="paid"/> of its <paramref name="years"/> payouts: what the payouts
    /// still to come are worth today, A(1 - (1 + i)^-(n - k)) / i, or P(n - k) / n at 0 %.
    /// </summary>
    public static decimal PotAfterPayouts(decimal pot, decimal rate, int years, int paid) =>
        rate == 0m
            ? pot * (years - paid) / years
            : Oracle.AnnuityPayment(pot, rate, years) * (1m - DecimalMath.Pow(1m + rate, paid - years)) / rate;

    /// <summary>
    /// The real value of amounts made at the start of years 1, 2, 3 and so on, with constant inflation: each amount
    /// divided by (1 + π)^(t - 1).
    /// </summary>
    public static decimal DeflatedAtStart(IEnumerable<decimal> amounts, decimal inflation) =>
        amounts.Select((amount, index) => amount / DecimalMath.Pow(1m + inflation, index)).Sum();

    /// <summary>
    /// The real value of amounts made at the end of years 1, 2, 3 and so on, with constant inflation: each amount
    /// divided by (1 + π)^t.
    /// </summary>
    public static decimal DeflatedAtEnd(IEnumerable<decimal> amounts, decimal inflation) =>
        amounts.Select((amount, index) => amount / DecimalMath.Pow(1m + inflation, index + 1)).Sum();
}
