namespace InterestEngine.Mortgage.Tests.TestSupport;

/// <summary>
/// Shorthands for taxed mortgages: flat rates, and a mortgage whose interest is a round amount, so the hand-checked
/// values stay round.
/// </summary>
internal static class Taxes
{
    /// <summary>The calendar year the taxed calculations start in.</summary>
    public const int StartYear = 2026;

    /// <summary>What <see cref="InterestOnly"/> borrows: at 6 % a year, €1,000 of interest a month.</summary>
    public const decimal Borrowed = 200_000m;

    /// <summary>
    /// An interest-only mortgage at 6 % a year whose interest is deductible for 360 months: on <see cref="Borrowed"/> it
    /// charges €1,000 of deductible interest every month, €12,000 a year.
    /// </summary>
    public static MortgageOptions InterestOnly(int termInMonths = 360) =>
        Mortgages.Options(MortgageRepaymentType.InterestOnly, 0.06m, termInMonths) with { InterestDeductionMonths = 360 };

    /// <summary>An income tax of one rate, without credits.</summary>
    public static IncomeTax FlatIncomeTax(decimal rate) => new() { Brackets = Brackets.Flat(rate) };

    /// <summary>Own-home rules with an imputed rent of one rate, and no maximum deduction rate.</summary>
    /// <param name="imputedRent">The imputed rent as a share of the home value.</param>
    /// <param name="excessImputedRentDeduction">The share of an imputed rent above the interest deducted again.</param>
    public static OwnHomeTax OwnHome(decimal imputedRent = 0m, decimal excessImputedRentDeduction = 0m) => new()
    {
        ImputedRent = Brackets.Flat(imputedRent),
        ExcessImputedRentDeduction = excessImputedRentDeduction,
    };

    /// <summary>
    /// A system with an income tax of one rate and no credits, and the <see cref="OwnHome"/> rules, in every year.
    /// </summary>
    public static TaxSystem Flat(decimal rate, decimal imputedRent = 0m, decimal excessImputedRentDeduction = 0m) => new()
    {
        IncomeTax = [FlatIncomeTax(rate)],
        OwnHome = [OwnHome(imputedRent, excessImputedRentDeduction)],
    };

    /// <summary>A taxation from 2026 with one income in every year, which follows inflation.</summary>
    public static Taxation Of(TaxSystem system, decimal income = 100_000m) => new()
    {
        System = system,
        StartYear = StartYear,
        Income = [new Income { Amount = income }],
    };

    /// <summary>The options taxed under a system from 2026, for one income in every year, with a home value.</summary>
    public static MortgageOptions TaxedWith(
        this MortgageOptions options,
        TaxSystem system,
        decimal income = 100_000m,
        decimal homeValue = 0m) =>
        options with { Taxation = Of(system, income), HomeValue = homeValue };

    /// <summary>The options with their taxation changed.</summary>
    public static MortgageOptions WithTaxation(this MortgageOptions options, Func<Taxation, Taxation> change) =>
        options with { Taxation = change(options.Taxation.ShouldNotBeNull()) };
}
