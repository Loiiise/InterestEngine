namespace InterestEngine.Core;

/// <summary>
/// The level payment that pays off a balance in a number of periods at a constant rate per period: an annuity, such
/// as the payment of a loan or the payout of a pension.
/// </summary>
public static class Annuity
{
    /// <summary>
    /// The equal payment at the end of every period that pays off <paramref name="balance"/> in exactly
    /// <paramref name="periods"/> periods at <paramref name="rate"/> per period: B·r / (1 - (1 + r)^-n), or B / n at
    /// 0 %.
    /// </summary>
    /// <param name="balance">
    /// What is owed, or held, at the start of the first period. The payment is proportional to it, so a balance below
    /// zero gives a payment below zero.
    /// </param>
    /// <param name="rate">The rate per period as a fraction, e.g. <c>0.01m</c> for 1 %. It must be above -100 %.</param>
    /// <param name="periods">The number of periods, at least 1. A single period pays the balance with its interest.</param>
    /// <returns>The payment of every period.</returns>
    /// <remarks>
    /// The power is taken of whichever of 1 + r and 1 / (1 + r) is below 1, so a long term or an extreme rate can't
    /// overflow it.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="rate"/> is -100 % or lower, or <paramref name="periods"/> is less than 1.
    /// </exception>
    public static decimal Payment(decimal balance, decimal rate, int periods)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(rate, -1m);
        ArgumentOutOfRangeException.ThrowIfLessThan(periods, 1);

        // Above 0 % the payment is B·r / (1 - (1 + r)^-n); below it, the same multiplied by (1 + r)^n over itself,
        // B·r·(1 + r)^n / ((1 + r)^n - 1). Either way the power taken is at most 1. At 0 %, or at a rate too small to
        // change the power in decimal's precision, the payments simply split the balance.
        if (rate > 0m)
        {
            var denominator = 1m - DecimalPower.Of(1m / (1m + rate), periods);
            return denominator == 0m ? balance / periods : balance * rate / denominator;
        }

        var growth = DecimalPower.Of(1m + rate, periods);
        return growth == 1m ? balance / periods : balance * rate * growth / (growth - 1m);
    }
}
