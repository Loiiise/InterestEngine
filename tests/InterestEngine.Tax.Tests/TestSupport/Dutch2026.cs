namespace InterestEngine.Tax.Tests.TestSupport;

/// <summary>
/// The Dutch rules of 2026, written out in the tests so the calculations can be checked without the preset, and the
/// preset against them.
/// </summary>
internal static class Dutch2026
{
    /// <summary>Box 1 below the state pension age: 35.75 %, 37.56 % from €38,883 and 49.50 % from €78,426.</summary>
    public static Brackets Box1 => [new(0m, 0.3575m), new(38_883m, 0.3756m), new(78_426m, 0.4950m)];

    /// <summary>Box 1 from the state pension age: no AOW premium in the first bracket.</summary>
    public static Brackets Box1StatePensionAge => [new(0m, 0.1785m), new(38_883m, 0.3756m), new(78_426m, 0.4950m)];

    /// <summary>The algemene heffingskorting: €3,115, less 6.398 % of the taxable income above €29,736.</summary>
    public static TaxCredit GeneralCredit => new()
    {
        Amount = 3_115m,
        Brackets = [new(0m, 0m), new(29_736m, -0.06398m)],
    };

    /// <summary>
    /// The arbeidskorting on the income from work: 8.324 % up to €11,965, 31.009 % up to €25,845, 1.95 % up to €45,592,
    /// and less 6.51 % above.
    /// </summary>
    public static TaxCredit LabourCredit => new()
    {
        Basis = TaxCreditBasis.OwnIncome,
        Brackets = [new(0m, 0.08324m), new(11_965m, 0.31009m), new(25_845m, 0.0195m), new(45_592m, -0.0651m)],
    };

    /// <summary>The algemene heffingskorting from the state pension age: €1,556, less 3.195 % above €29,736.</summary>
    public static TaxCredit GeneralCreditStatePensionAge => new()
    {
        Amount = 1_556m,
        Brackets = [new(0m, 0m), new(29_736m, -0.03195m)],
    };

    /// <summary>The ouderenkorting: €2,067, less 15 % of the income above €46,002.</summary>
    public static TaxCredit ElderlyCredit => new()
    {
        Amount = 2_067m,
        Brackets = [new(0m, 0m), new(46_002m, -0.15m)],
    };

    public static IncomeTax IncomeTax => new() { Brackets = Box1, Credits = [GeneralCredit, LabourCredit] };

    public static IncomeTax IncomeTaxStatePensionAge => new()
    {
        Brackets = Box1StatePensionAge,
        Credits = [GeneralCreditStatePensionAge, ElderlyCredit],
    };

    /// <summary>The eigenwoningforfait: 0.35 % of the home value, and 2.35 % of the part above €1,350,000.</summary>
    public static Brackets ImputedRent => [new(0m, 0.0035m), new(1_350_000m, 0.0235m)];

    /// <summary>The own home in 2026: the eigenwoningforfait, Wet Hillen at 71.867 %, and deductions at 37.56 % at most.</summary>
    public static OwnHomeTax OwnHome => new()
    {
        ImputedRent = ImputedRent,
        ExcessImputedRentDeduction = 0.71867m,
        MaximumDeductionRate = 0.3756m,
    };

    /// <summary>Box 3 on savings in 2026: 1.28 % deemed on the wealth above €59,357, at 36 %, with counter-evidence.</summary>
    public static CapitalTax Box3Savings => new()
    {
        Base = CapitalTaxBase.DeemedReturn,
        Allowance = 59_357m,
        DeemedReturn = Brackets.Flat(0.0128m),
        CounterEvidence = true,
        Brackets = Brackets.Flat(0.36m),
    };

    /// <summary>Box 3 on other assets in 2026: 6.00 % deemed.</summary>
    public static CapitalTax Box3OtherAssets => Box3Savings with { DeemedReturn = Brackets.Flat(0.06m) };

    /// <summary>
    /// The Wet werkelijk rendement box 3 from 2029: the actual return above €1,800, at 35.5 % up to €60,000 and 38.5 %
    /// above, carrying forward the part of a loss above €500.
    /// </summary>
    public static CapitalTax ActualReturn2029 => new()
    {
        Base = CapitalTaxBase.ActualReturn,
        Allowance = 1_800m,
        Brackets = [new(0m, 0.355m), new(60_000m, 0.385m)],
        CarryForwardLosses = true,
        LossThreshold = 500m,
    };

    /// <summary>The same bill's tax on the realized gain on real estate.</summary>
    public static CapitalTax CapitalGains2029 => ActualReturn2029 with { Base = CapitalTaxBase.RealizedGain };

    /// <summary>
    /// Debts in box 3 in 2026: the debts above €3,800 (the schuldendrempel) count against the capital, with a deemed
    /// return of 2.70 %.
    /// </summary>
    public static DebtDeduction Box3Debts => new() { Threshold = 3_800m, DeemedReturn = 0.027m };

    /// <summary>Debts under the bill from 2029: the interest on every debt lowers the actual return, without a threshold.</summary>
    public static DebtDeduction Debts2029 => new();

    /// <summary>A system with every 2026 rule, open-ended.</summary>
    public static TaxSystem System => new()
    {
        IncomeTax = [IncomeTax],
        IncomeTaxFromStatePensionAge = [IncomeTaxStatePensionAge],
        OwnHome = [OwnHome],
        Savings = [Box3Savings],
        Investments = [Box3OtherAssets],
        RealEstate = [Box3OtherAssets],
    };
}
