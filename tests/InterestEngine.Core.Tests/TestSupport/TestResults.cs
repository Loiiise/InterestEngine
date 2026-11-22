namespace InterestEngine.Core.Tests.TestSupport;

internal static class TestResults
{
    /// <summary>A period result in which nothing happened, with a recognisable balance.</summary>
    public static PeriodResult Create(int periodNumber, decimal balance) =>
        new()
        {
            PeriodNumber = periodNumber,
            Currency = Currency.EUR,
            InterestRate = 0m,
            InflationRate = 0m,
            RealInterestRate = 0m,
            PriceIndex = 1m,
            OpeningBalance = new Amount(balance, balance),
            Adjustment = default,
            Interest = default,
            ClosingBalance = new Amount(balance, balance),
            TotalAdjustments = default,
            TotalInterest = default,
        };
}
