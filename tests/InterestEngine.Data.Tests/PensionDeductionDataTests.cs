namespace InterestEngine.Data.Tests;

// The deduction limit as a formula: an amount, plus a share of the income that counts (up to a cap, above a franchise),
// minus a factor times the pension built up elsewhere, kept between a minimum and a maximum.
public class PensionDeductionDataTests
{
    private static readonly PensionDeductionData Jaarruimte2026 = new()
    {
        Basis = PensionDeductionBasis.PreviousYearIncome,
        Rate = 0.30m,
        IncomeCap = 137_800m,
        Franchise = 19_172m,
        AccrualFactor = 6.27m,
    };

    [Fact]
    public void A_new_formula_counts_last_years_income_and_gives_nothing()
    {
        var formula = new PensionDeductionData();

        formula.Basis.ShouldBe(PensionDeductionBasis.PreviousYearIncome);
        formula.Calculate(Context(income: 60_000m, previousYearIncome: 60_000m)).ShouldBe(0m);
    }

    [Fact]
    public void It_holds_the_jaarruimte_the_preset_had_as_a_lambda()
    {
        foreach (var (income, previous, accrual) in SameRules.Situations)
        {
            var context = new DeductionLimitContext(2026, income, previous, accrual);
            Jaarruimte2026.Calculate(context).ShouldBe(Preset2026.Jaarruimte(context));
        }
    }

    [Fact]
    public void The_basis_picks_this_years_or_last_years_income()
    {
        var formula = new PensionDeductionData { Rate = 0.1m };
        var context = Context(income: 50_000m, previousYearIncome: 30_000m);

        formula.Calculate(context).ShouldBe(3_000m);
        new PensionDeductionData { Basis = PensionDeductionBasis.Income, Rate = 0.1m }.Calculate(context).ShouldBe(5_000m);
    }

    [Theory]
    [InlineData(5_000, 0)]
    [InlineData(30_000, 2_000)]
    [InlineData(50_000, 4_000)]
    [InlineData(80_000, 4_000)]
    public void The_income_counts_above_the_franchise_and_up_to_the_cap(decimal income, decimal limit) =>
        new PensionDeductionData { Rate = 0.1m, IncomeCap = 50_000m, Franchise = 10_000m }
            .Calculate(Context(previousYearIncome: income))
            .ShouldBe(limit);

    [Fact]
    public void Without_a_cap_all_of_the_income_counts() =>
        new PensionDeductionData { Rate = 0.1m }.Calculate(Context(previousYearIncome: 1_000_000m)).ShouldBe(100_000m);

    [Fact]
    public void A_fixed_limit_is_an_amount_alone()
    {
        var formula = new PensionDeductionData { Amount = 1_500m };

        formula.Calculate(Context(previousYearIncome: 0m)).ShouldBe(1_500m);
        formula.Calculate(Context(previousYearIncome: 100_000m)).ShouldBe(1_500m);
    }

    [Fact]
    public void The_amount_and_the_share_of_the_income_add_up() =>
        new PensionDeductionData { Amount = 1_000m, Rate = 0.1m }.Calculate(Context(previousYearIncome: 20_000m))
            .ShouldBe(3_000m);

    [Fact]
    public void The_pension_built_up_elsewhere_lowers_the_limit() =>
        new PensionDeductionData { Rate = 0.1m, AccrualFactor = 2m }.Calculate(Context(previousYearIncome: 50_000m, accrual: 1_000m))
            .ShouldBe(3_000m);

    [Fact]
    public void The_limit_is_never_negative() =>
        new PensionDeductionData { Rate = 0.1m, AccrualFactor = 10m }.Calculate(Context(previousYearIncome: 50_000m, accrual: 1_000m))
            .ShouldBe(0m);

    [Fact]
    public void The_limit_is_kept_between_the_minimum_and_the_maximum()
    {
        var formula = new PensionDeductionData { Rate = 0.1m, Minimum = 500m, Maximum = 3_000m };

        formula.Calculate(Context(previousYearIncome: 2_000m)).ShouldBe(500m);
        formula.Calculate(Context(previousYearIncome: 20_000m)).ShouldBe(2_000m);
        formula.Calculate(Context(previousYearIncome: 40_000m)).ShouldBe(3_000m);
    }

    /// <summary>A year's incomes and accrual, in money of the first year.</summary>
    private static DeductionLimitContext Context(decimal income = 0m, decimal previousYearIncome = 0m, decimal accrual = 0m) =>
        new(2026, income, previousYearIncome, accrual);
}
