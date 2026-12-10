namespace InterestEngine.Runner.Tests.TestSupport;

/// <summary>
/// Settings the tests calculate: short, and with 100 runs, the fewest the standard bands allow, so the suite stays fast.
/// </summary>
internal static class Samples
{
    public static RateSetting Fixed(decimal rate) => new() { Minimum = rate, Maximum = rate };

    public static RateSetting Between(decimal minimum, decimal maximum) => new() { Minimum = minimum, Maximum = maximum };

    /// <summary>Random runs, included.</summary>
    public static ScenarioSettings Runs(int runs, int seed = 7) => new() { IncludeRandomRuns = true, Runs = runs, Seed = seed };

    /// <summary>The page's example pot over 3 years, without random runs: the three scenarios only.</summary>
    public static CompoundInterestSettings ScenariosOnly(int years = 3) => new() { Years = years };

    /// <summary>The page's example pot, over 3 years with 100 runs.</summary>
    public static CompoundInterestSettings Compound(int years = 3, int runs = 100) =>
        new() { Years = years, Scenarios = Runs(runs) };

    /// <summary>A pot at a fixed 5 % with a fixed 2 % inflation: one path.</summary>
    public static CompoundInterestSettings FixedCompound(int years = 3) =>
        new() { Years = years, Return = Fixed(0.05m), Inflation = Fixed(0.02m) };

    /// <summary>The page's example loan: a fixed rate, so one path.</summary>
    public static LoanSettings Loan() => new();

    /// <summary>A loan whose rate varies from 6 to 10 %, over 2 years with 100 runs.</summary>
    public static LoanSettings RangedLoan(int runs = 100) =>
        new() { InterestRate = Between(0.06m, 0.10m), TermInMonths = 24, Scenarios = Runs(runs) };

    /// <summary>The page's example mortgage over 12 years, fixed for 5 and then 3–6 %, with 100 runs.</summary>
    public static MortgageSettings Mortgage(int years = 12, int runs = 100) =>
        new() { TermYears = years, FixedRateMonths = 60, Scenarios = Runs(runs) };

    /// <summary>A mortgage over 5 years at its agreed rate and a fixed 2 % inflation: one path.</summary>
    public static MortgageSettings FixedMortgage(int years = 5) =>
        new() { TermYears = years, FollowUpRate = null, Inflation = Fixed(0.02m) };

    /// <summary>The page's example pension with 5 years of saving and 3 of payouts, and 100 runs.</summary>
    public static PensionSettings Pension(int runs = 100) =>
        new() { AccumulationYears = 5, PayoutYears = 3, Scenarios = Runs(runs) };

    /// <summary>A pension at a fixed 5 % with a fixed 2 % inflation: one path.</summary>
    public static PensionSettings FixedPension() =>
        new() { AccumulationYears = 5, PayoutYears = 3, Return = Fixed(0.05m), Inflation = Fixed(0.02m) };
}
