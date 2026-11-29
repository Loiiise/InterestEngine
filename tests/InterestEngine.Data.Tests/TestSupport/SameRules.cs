namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// Compares tax systems rule by rule. Two systems built apart are never equal when they have a deduction limit, as their
/// limits are two delegates, so the limits are compared by what they give instead.
/// </summary>
internal static class SameRules
{
    /// <summary>Incomes and pension accruals to compare deduction limits on, from nothing to above every cap.</summary>
    public static readonly (decimal Income, decimal PreviousYearIncome, decimal Accrual)[] Situations =
    [
        .. from income in new[] { 0m, 10_000m, 19_172m, 40_000m, 60_000m, 137_800m, 250_000m }
           from previous in new[] { 0m, 18_475m, 30_000m, 60_000m, 137_800m, 250_000m }
           from accrual in new[] { 0m, 500m, 1_200m, 5_000m }
           select (income, previous, accrual),
    ];

    /// <summary>Checks that a system has every rule of another, in the same order, and the same deduction limit.</summary>
    public static void ShouldHaveTheRulesOf(this TaxSystem actual, TaxSystem expected)
    {
        actual.IncomeTax.ShouldBe(expected.IncomeTax);
        actual.IncomeTaxFromStatePensionAge.ShouldBe(expected.IncomeTaxFromStatePensionAge);
        actual.OwnHome.ShouldBe(expected.OwnHome);
        actual.Savings.ShouldBe(expected.Savings);
        actual.Investments.ShouldBe(expected.Investments);
        actual.RealEstate.ShouldBe(expected.RealEstate);
        actual.Debts.ShouldBe(expected.Debts);
        actual.AmountsIndexation.ShouldBe(expected.AmountsIndexation);
        actual.ShouldHaveTheLimitOf(expected.PensionDeductionLimit);
    }

    /// <summary>Checks that a system's deduction limit gives what another limit gives, in every situation.</summary>
    public static void ShouldHaveTheLimitOf(this TaxSystem actual, Func<DeductionLimitContext, decimal>? expected)
    {
        if (expected is null)
        {
            actual.PensionDeductionLimit.ShouldBeNull();
            return;
        }

        var limit = actual.PensionDeductionLimit.ShouldNotBeNull();
        foreach (var (income, previous, accrual) in Situations)
        {
            var context = new DeductionLimitContext(2026, income, previous, accrual);
            limit(context).ShouldBe(expected(context), $"income {income}, last year {previous}, accrual {accrual}");
        }
    }
}
