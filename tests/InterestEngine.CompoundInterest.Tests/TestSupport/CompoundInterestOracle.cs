namespace InterestEngine.CompoundInterest.Tests.TestSupport;

/// <summary>Expected outcomes worked out without going period by period like the calculator does.</summary>
internal static class CompoundInterestOracle
{
    /// <summary>
    /// The future value of contributions that grow by g every period (a growing annuity), made at the end of every
    /// period: C((1 + i)^n - (1 + g)^n) / (i - g), or nC(1 + i)^(n - 1) when i = g. Made at the start, every
    /// contribution earns one period more: times (1 + i).
    /// </summary>
    public static decimal GrowingContributions(
        decimal contribution,
        decimal growth,
        decimal rate,
        int periods,
        ContributionTiming timing)
    {
        var atEnd = rate == growth
            ? periods * contribution * DecimalMath.Pow(1m + rate, periods - 1)
            : contribution * (DecimalMath.Pow(1m + rate, periods) - DecimalMath.Pow(1m + growth, periods))
                / (rate - growth);
        return timing == ContributionTiming.Start ? atEnd * (1m + rate) : atEnd;
    }

    /// <summary>
    /// The future value of every contribution compounded on its own. The contribution of period k earns interest for
    /// n - k + 1 periods when it is made at the start, and for n - k periods when it is made at the end.
    /// </summary>
    public static decimal EachContribution(
        Func<int, decimal> contribution,
        decimal rate,
        int periods,
        ContributionTiming timing)
    {
        var total = 0m;
        for (var period = 1; period <= periods; period++)
        {
            var periodsOfInterest = periods - period + (timing == ContributionTiming.Start ? 1 : 0);
            total += contribution(period) * DecimalMath.Pow(1m + rate, periodsOfInterest);
        }

        return total;
    }

    /// <summary>
    /// The withdrawal per period that uses up a balance in exactly n periods: B·i / (1 - (1 + i)^-n) at the end of
    /// every period; at the start every withdrawal comes one period earlier, so divided by (1 + i).
    /// </summary>
    public static decimal Withdrawal(decimal balance, decimal rate, int periods, ContributionTiming timing)
    {
        var atEnd = Oracle.AnnuityPayment(balance, rate, periods);
        return timing == ContributionTiming.Start ? atEnd / (1m + rate) : atEnd;
    }
}
