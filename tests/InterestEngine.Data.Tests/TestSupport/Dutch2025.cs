namespace InterestEngine.Data.Tests.TestSupport;

/// <summary>
/// The Dutch rules of 2025, as the Belastingdienst gives them, written out in the tests so the version of 2025 can be
/// checked against them.
/// </summary>
internal static class Dutch2025
{
    /// <summary>Box 1 below the state pension age: 35.82 %, 37.48 % from €38,441 and 49.50 % from €76,817.</summary>
    public static Brackets Box1 => [new(0m, 0.3582m), new(38_441m, 0.3748m), new(76_817m, 0.4950m)];

    /// <summary>Box 1 from the state pension age: 17.92 % in the first bracket.</summary>
    public static Brackets Box1StatePensionAge => [new(0m, 0.1792m), new(38_441m, 0.3748m), new(76_817m, 0.4950m)];

    /// <summary>The algemene heffingskorting: €3,068, less 6.337 % of the taxable income above €28,406.</summary>
    public static TaxCredit GeneralCredit => new() { Amount = 3_068m, Brackets = [new(0m, 0m), new(28_406m, -0.06337m)] };

    /// <summary>
    /// The arbeidskorting: 8.053 % up to €12,169, 30.030 % up to €26,288, 2.258 % up to €43,071, and less 6.51 % above.
    /// </summary>
    public static TaxCredit LabourCredit => new()
    {
        Basis = TaxCreditBasis.OwnIncome,
        Brackets = [new(0m, 0.08053m), new(12_169m, 0.3003m), new(26_288m, 0.02258m), new(43_071m, -0.0651m)],
    };

    /// <summary>The algemene heffingskorting from the state pension age: €1,536, less 3.170 % above €28,406.</summary>
    public static TaxCredit GeneralCreditStatePensionAge => new()
    {
        Amount = 1_536m,
        Brackets = [new(0m, 0m), new(28_406m, -0.0317m)],
    };

    /// <summary>The ouderenkorting: €2,035, less 15 % of the income above €45,308.</summary>
    public static TaxCredit ElderlyCredit => new() { Amount = 2_035m, Brackets = [new(0m, 0m), new(45_308m, -0.15m)] };

    /// <summary>The eigenwoningforfait: 0.35 % of the home value, and 2.35 % of the part above €1,330,000.</summary>
    public static Brackets ImputedRent => [new(0m, 0.0035m), new(1_330_000m, 0.0235m)];

    /// <summary>The own home in 2025: the eigenwoningforfait, Wet Hillen at 76.667 %, and deductions at 37.48 % at most.</summary>
    public static OwnHomeTax OwnHome => new()
    {
        ImputedRent = ImputedRent,
        ExcessImputedRentDeduction = 0.76667m,
        MaximumDeductionRate = 0.3748m,
    };

    /// <summary>Box 3 on savings in 2025: the final 1.37 % deemed on the wealth above €57,684, at 36 %, with counter-evidence.</summary>
    public static CapitalTax Box3Savings => new()
    {
        Base = CapitalTaxBase.DeemedReturn,
        Allowance = 57_684m,
        DeemedReturn = Brackets.Flat(0.0137m),
        CounterEvidence = true,
        Brackets = Brackets.Flat(0.36m),
    };

    /// <summary>Box 3 on other assets in 2025: 5.88 % deemed.</summary>
    public static CapitalTax Box3OtherAssets => Box3Savings with { DeemedReturn = Brackets.Flat(0.0588m) };

    /// <summary>Debts in box 3 in 2025: the debts above €3,800 count, with the final deemed return of 2.70 %.</summary>
    public static DebtDeduction Box3Debts => new() { Threshold = 3_800m, DeemedReturn = 0.027m };
}
