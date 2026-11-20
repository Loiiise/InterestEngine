namespace InterestEngine.Pension.Tests.TestSupport;

/// <summary>Shorthands for taxed pensions: flat rates, so the hand-checked values stay round.</summary>
internal static class Taxes
{
    /// <summary>The calendar year the taxed calculations start in.</summary>
    public const int StartYear = 2026;

    /// <summary>An income tax of one rate, without credits.</summary>
    public static IncomeTax FlatIncomeTax(decimal rate) => new() { Brackets = Brackets.Flat(rate) };

    /// <summary>A system with an income tax of one rate and no credits in every year, and no capital taxes.</summary>
    public static TaxSystem Flat(decimal rate) => new() { IncomeTax = [FlatIncomeTax(rate)] };

    /// <summary>A system with capital taxes on investments only, so the contributions and payouts are untaxed.</summary>
    public static TaxSystem OnInvestments(params CapitalTax[] rules) => new() { Investments = rules };

    public static CapitalTax Wealth(decimal rate) =>
        new() { Base = CapitalTaxBase.Wealth, Brackets = Brackets.Flat(rate) };

    public static CapitalTax ActualReturn(decimal rate) =>
        new() { Base = CapitalTaxBase.ActualReturn, Brackets = Brackets.Flat(rate) };

    public static CapitalTax RealizedGain(decimal rate) =>
        new() { Base = CapitalTaxBase.RealizedGain, Brackets = Brackets.Flat(rate) };

    /// <summary>A taxation from 2026 with one income in every year, which follows inflation.</summary>
    public static Taxation Of(TaxSystem system, decimal income = 50_000m) => new()
    {
        System = system,
        StartYear = StartYear,
        Income = [new Income { Amount = income }],
    };

    /// <summary>The options taxed under a system from 2026, for one income in every year.</summary>
    public static PensionOptions TaxedWith(this PensionOptions options, TaxSystem system, decimal income = 50_000m) =>
        options with { Taxation = Of(system, income) };

    /// <summary>The options with their taxation changed.</summary>
    public static PensionOptions WithTaxation(this PensionOptions options, Func<Taxation, Taxation> change) =>
        options with { Taxation = change(options.Taxation.ShouldNotBeNull()) };
}
