namespace InterestEngine.CompoundInterest.Tests.TestSupport;

/// <summary>Shorthands for taxed calculations: flat rates, so the hand-checked values stay round.</summary>
internal static class Taxes
{
    /// <summary>The calendar year the taxed calculations start in.</summary>
    public const int StartYear = 2026;

    public static CapitalTax Wealth(decimal rate, decimal allowance = 0m) =>
        new() { Base = CapitalTaxBase.Wealth, Allowance = allowance, Brackets = Brackets.Flat(rate) };

    public static CapitalTax DeemedReturn(
        decimal deemedReturn,
        decimal rate,
        decimal allowance = 0m,
        bool counterEvidence = false) =>
        new()
        {
            Base = CapitalTaxBase.DeemedReturn,
            Allowance = allowance,
            DeemedReturn = Brackets.Flat(deemedReturn),
            CounterEvidence = counterEvidence,
            Brackets = Brackets.Flat(rate),
        };

    public static CapitalTax ActualReturn(
        decimal rate,
        decimal allowance = 0m,
        bool carryForwardLosses = false,
        decimal lossThreshold = 0m) =>
        new()
        {
            Base = CapitalTaxBase.ActualReturn,
            Allowance = allowance,
            Brackets = Brackets.Flat(rate),
            CarryForwardLosses = carryForwardLosses,
            LossThreshold = lossThreshold,
        };

    public static CapitalTax RealizedGain(decimal rate, decimal allowance = 0m, bool carryForwardLosses = false) =>
        ActualReturn(rate, allowance, carryForwardLosses) with { Base = CapitalTaxBase.RealizedGain };

    /// <summary>A rule of every base, at the rates of the given one.</summary>
    public static CapitalTax OfBase(CapitalTaxBase taxBase) => taxBase switch
    {
        CapitalTaxBase.Wealth => Wealth(0.01m),
        CapitalTaxBase.DeemedReturn => DeemedReturn(0.04m, 0.3m, allowance: 500m),
        CapitalTaxBase.ActualReturn => ActualReturn(0.3m, allowance: 10m),
        _ => RealizedGain(0.3m, allowance: 10m),
    };

    /// <summary>A taxation that starts in 2026 and taxes investments with the given rules.</summary>
    public static Taxation OfInvestments(params CapitalTax[] rules) =>
        new() { System = new TaxSystem { Investments = rules }, StartYear = StartYear };

    /// <summary>The options of a pot of investments taxed with the given rules from 2026.</summary>
    public static CompoundInterestOptions TaxedWith(this CompoundInterestOptions options, params CapitalTax[] rules) =>
        options with { Taxation = OfInvestments(rules), AssetClass = AssetClass.Investments };
}
