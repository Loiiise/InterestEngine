namespace InterestEngine.Core.Tests.TestSupport;

/// <summary>Closed-form formulas that give the expected outcome without going period by period.</summary>
internal static class Oracle
{
    /// <summary>The future value of a starting amount: P(1 + i)^n.</summary>
    public static decimal Compound(decimal amount, decimal rate, int periods) =>
        amount * DecimalMath.Pow(1m + rate, periods);

    /// <summary>The future value of a deposit at the start of every period (annuity due): C(1 + i)((1 + i)^n - 1) / i.</summary>
    public static decimal DepositsAtStart(decimal deposit, decimal rate, int periods) =>
        rate == 0m
            ? deposit * periods
            : deposit * (1m + rate) * (DecimalMath.Pow(1m + rate, periods) - 1m) / rate;

    /// <summary>The future value of a deposit at the end of every period (ordinary annuity): C((1 + i)^n - 1) / i.</summary>
    public static decimal DepositsAtEnd(decimal deposit, decimal rate, int periods) =>
        rate == 0m
            ? deposit * periods
            : deposit * (DecimalMath.Pow(1m + rate, periods) - 1m) / rate;

    /// <summary>The payment at the end of every period that pays off a loan in n periods: P·i / (1 - (1 + i)^-n).</summary>
    public static decimal AnnuityPayment(decimal principal, decimal rate, int periods) =>
        rate == 0m
            ? principal / periods
            : principal * rate / (1m - DecimalMath.Pow(1m + rate, -periods));

    /// <summary>The price index after n periods of constant inflation: (1 + π)^n.</summary>
    public static decimal PriceIndex(decimal inflation, int periods) => DecimalMath.Pow(1m + inflation, periods);

    /// <summary>The real interest rate by the Fisher equation: (1 + i) / (1 + π) - 1.</summary>
    public static decimal FisherRate(decimal rate, decimal inflation) => (1m + rate) / (1m + inflation) - 1m;
}
