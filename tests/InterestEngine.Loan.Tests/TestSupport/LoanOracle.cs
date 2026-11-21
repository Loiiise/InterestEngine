namespace InterestEngine.Loan.Tests.TestSupport;

/// <summary>Expected outcomes worked out without going period by period like the calculator does.</summary>
internal static class LoanOracle
{
    /// <summary>
    /// The debt still owed after <paramref name="paid"/> payments of <paramref name="payment"/> at the end of every
    /// period: what the amount borrowed grew to, minus what the payments grew to, B(1 + i)^k - P((1 + i)^k - 1) / i, or
    /// B - kP at 0 %.
    /// </summary>
    public static decimal DebtAfter(decimal principal, decimal rate, decimal payment, int paid)
    {
        if (rate == 0m)
        {
            return principal - paid * payment;
        }

        var growth = DecimalMath.Pow(1m + rate, paid);
        return principal * growth - payment * (growth - 1m) / rate;
    }

    /// <summary>
    /// The debt an annuity still owes after <paramref name="paid"/> of its <paramref name="periods"/> payments: what the
    /// payments still to come are worth today, A(1 - (1 + i)^-(n - k)) / i, or B(n - k) / n at 0 %.
    /// </summary>
    public static decimal AnnuityDebt(decimal principal, decimal rate, int periods, int paid) =>
        rate == 0m
            ? principal * (periods - paid) / periods
            : Oracle.AnnuityPayment(principal, rate, periods) * (1m - DecimalMath.Pow(1m + rate, paid - periods)) / rate;

    /// <summary>The interest an annuity charges over its whole term: n payments minus the amount borrowed.</summary>
    public static decimal AnnuityTotalInterest(decimal principal, decimal rate, int periods) =>
        periods * Oracle.AnnuityPayment(principal, rate, periods) - principal;

    /// <summary>The interest of period t of a linear loan, charged on the debt still owed: i·B(n - t + 1) / n.</summary>
    public static decimal LinearInterest(decimal principal, decimal rate, int periods, int period) =>
        rate * principal * (periods - period + 1) / periods;

    /// <summary>The interest a linear loan charges over its whole term: i·B(n + 1) / 2.</summary>
    public static decimal LinearTotalInterest(decimal principal, decimal rate, int periods) =>
        rate * principal * (periods + 1) / 2m;

    /// <summary>
    /// How many payments of <paramref name="payment"/> pay off <paramref name="principal"/>: the first k after which
    /// <see cref="DebtAfter"/> is no longer positive. The payment must be more than the first period's interest.
    /// </summary>
    public static int PaymentsToPayOff(decimal principal, decimal rate, decimal payment)
    {
        var paid = 1;
        while (DebtAfter(principal, rate, payment, paid) > 0m)
        {
            paid++;
        }

        return paid;
    }

    /// <summary>
    /// The last payment of a fixed-payment loan: what is still owed after all the full payments, with the interest of
    /// its period.
    /// </summary>
    public static decimal LastPayment(decimal principal, decimal rate, decimal payment)
    {
        var fullPayments = PaymentsToPayOff(principal, rate, payment) - 1;
        return DebtAfter(principal, rate, payment, fullPayments) * (1m + rate);
    }
}
