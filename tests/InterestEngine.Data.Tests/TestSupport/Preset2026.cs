namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// The Dutch preset as InterestEngine.Tax built it in code before the presets moved to data files, kept here so the file
/// can be shown to hold exactly the same rules.
/// </summary>
internal static class Preset2026
{
    /// <summary>The preset, built as it was.</summary>
    public static TaxSystem System { get; } = Create();

    /// <summary>The preset's jaarruimte, as it was: a lambda.</summary>
    public static decimal Jaarruimte(DeductionLimitContext context)
    {
        var premiumBase = Math.Max(0m, Math.Min(context.PreviousYearIncome, 137_800m) - 19_172m);
        return Math.Max(0m, 0.30m * premiumBase - 6.27m * context.PensionAccrual);
    }

    private static TaxSystem Create()
    {
        var deemedReturn = new CapitalTax
        {
            UntilYear = 2028,
            Base = CapitalTaxBase.DeemedReturn,
            Allowance = 59_357m,
            DeemedReturn = Brackets.Flat(0.0128m),
            CounterEvidence = true,
            Brackets = Brackets.Flat(0.36m),
        };
        var otherAssetsDeemedReturn = deemedReturn with { DeemedReturn = Brackets.Flat(0.06m) };
        var actualReturn = new CapitalTax
        {
            FromYear = 2029,
            Base = CapitalTaxBase.ActualReturn,
            Allowance = 1_800m,
            Brackets = [new(0m, 0.355m), new(60_000m, 0.385m)],
            CarryForwardLosses = true,
            LossThreshold = 500m,
        };

        Brackets imputedRent = [new(0m, 0.0035m), new(1_350_000m, 0.0235m)];
        var withoutHillen = new OwnHomeTax { FromYear = 2041, ImputedRent = imputedRent, MaximumDeductionRate = 0.3756m };

        return new TaxSystem
        {
            IncomeTax = [Dutch2026.IncomeTax],
            IncomeTaxFromStatePensionAge = [Dutch2026.IncomeTaxStatePensionAge],
            OwnHome =
            [
                .. Enumerable.Range(2026, 15).Select(year => withoutHillen with
                {
                    FromYear = year == 2026 ? null : year,
                    UntilYear = year,
                    ExcessImputedRentDeduction = 0.71867m - 0.048m * (year - 2026),
                }),
                withoutHillen,
            ],
            Savings = [deemedReturn, actualReturn],
            Investments = [otherAssetsDeemedReturn, actualReturn],
            RealEstate = [otherAssetsDeemedReturn, actualReturn with { Base = CapitalTaxBase.RealizedGain }],
            Debts =
            [
                new DebtDeduction { UntilYear = 2028, Threshold = 3_800m, DeemedReturn = 0.027m },
                new DebtDeduction { FromYear = 2029 },
            ],
            PensionDeductionLimit = Jaarruimte,
        };
    }
}
