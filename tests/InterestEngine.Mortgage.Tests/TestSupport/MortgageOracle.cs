namespace InterestEngine.Mortgage.Tests.TestSupport;

/// <summary>Expected outcomes worked out without going month by month like the calculator does.</summary>
internal static class MortgageOracle
{
    /// <summary>
    /// The debt an annuity still owes after <paramref name="paid"/> of its <paramref name="months"/> payments: what the
    /// payments still to come are worth today, A(1 - (1 + i)^-(n - k)) / i, or P(n - k) / n at 0 %.
    /// </summary>
    public static decimal AnnuityDebt(decimal principal, decimal rate, int months, int paid) =>
        rate == 0m
            ? principal * (months - paid) / months
            : Oracle.AnnuityPayment(principal, rate, months) * (1m - DecimalMath.Pow(1m + rate, paid - months)) / rate;

    /// <summary>The interest an annuity charges over its whole term: n payments minus the principal.</summary>
    public static decimal AnnuityTotalInterest(decimal principal, decimal rate, int months) =>
        months * Oracle.AnnuityPayment(principal, rate, months) - principal;

    /// <summary>The interest of month t of a linear loan, charged on the debt still owed: i·P(n - t + 1) / n.</summary>
    public static decimal LinearInterest(decimal principal, decimal rate, int months, int month) =>
        rate * principal * (months - month + 1) / months;

    /// <summary>The interest a linear loan charges over its whole term: i·P(n + 1) / 2.</summary>
    public static decimal LinearTotalInterest(decimal principal, decimal rate, int months) =>
        rate * principal * (months + 1) / 2m;

    /// <summary>
    /// The real value of amounts paid at the end of months 1, 2, 3 and so on, with constant monthly inflation: each
    /// amount divided by (1 + π)^t.
    /// </summary>
    public static decimal Deflated(IEnumerable<decimal> amounts, decimal monthlyInflation) =>
        amounts.Select((amount, index) => amount / DecimalMath.Pow(1m + monthlyInflation, index + 1)).Sum();
}
