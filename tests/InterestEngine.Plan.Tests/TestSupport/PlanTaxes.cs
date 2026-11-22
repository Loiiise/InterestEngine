namespace InterestEngine.Plan.Tests.TestSupport;

/// <summary>Shorthands for taxed plans: flat rates and round incomes, so the hand-checked values stay round.</summary>
internal static class PlanTaxes
{
    /// <summary>The calendar year the taxed plans start in.</summary>
    public const int StartYear = 2026;

    /// <summary>An income tax of one rate, without credits.</summary>
    public static IncomeTax FlatIncomeTax(decimal rate) => new() { Brackets = Brackets.Flat(rate) };

    /// <summary>A system with an income tax of one rate in every year, and nothing else.</summary>
    public static TaxSystem Flat(decimal rate) => new() { IncomeTax = [FlatIncomeTax(rate)] };

    /// <summary>
    /// A system with an income tax of one rate and own-home rules in every year: an imputed rent of one rate, and no
    /// maximum deduction rate, so the deductible interest saves the full rate.
    /// </summary>
    public static TaxSystem WithOwnHome(decimal rate, decimal imputedRent = 0m, decimal excessImputedRentDeduction = 0m) =>
        Flat(rate) with
        {
            OwnHome =
            [
                new OwnHomeTax
                {
                    ImputedRent = Brackets.Flat(imputedRent),
                    ExcessImputedRentDeduction = excessImputedRentDeduction,
                },
            ],
        };

    /// <summary>A tax on wealth of one rate, above an allowance.</summary>
    public static CapitalTax Wealth(decimal rate, decimal allowance = 0m) =>
        new() { Base = CapitalTaxBase.Wealth, Allowance = allowance, Brackets = Brackets.Flat(rate) };

    /// <summary>A tax on the actual return of one rate.</summary>
    public static CapitalTax ActualReturn(decimal rate) =>
        new() { Base = CapitalTaxBase.ActualReturn, Brackets = Brackets.Flat(rate) };

    /// <summary>A tax on realized gains of one rate.</summary>
    public static CapitalTax RealizedGain(decimal rate) =>
        new() { Base = CapitalTaxBase.RealizedGain, Brackets = Brackets.Flat(rate) };

    /// <summary>A taxation from 2026 under a system, with one income in every year that follows inflation.</summary>
    public static Taxation Of(TaxSystem system, decimal income = 50_000m) => new()
    {
        System = system,
        StartYear = StartYear,
        Income = [new Income { Amount = income }],
    };

    /// <summary>The pot with an asset class, so a taxed plan taxes it under that class.</summary>
    public static PotAccount Taxed(this PotAccount pot, AssetClass assetClass) =>
        pot with { Options = pot.Options with { AssetClass = assetClass } };

    /// <summary>The mortgage with its interest deductible for 360 months, also when it is interest-only.</summary>
    public static MortgageAccount Deductible(this MortgageAccount mortgage) =>
        mortgage with { Options = mortgage.Options with { InterestDeductionMonths = 360 } };

    /// <summary>A yearly contribution to a pension from cash, which stays the same every year.</summary>
    public static ContributeToPension Contribute(PensionAccount pension, decimal yearlyAmount) =>
        new() { Account = pension, YearlyAmount = yearlyAmount, AmountIndexation = Indexation.None };

    /// <summary>A contribution to a pension of the most that can be deducted, from cash.</summary>
    public static ContributeToPension MaxOut(PensionAccount pension) => new() { Account = pension };

    /// <summary>The income tax of the year that ends with a result, which a taxed plan reports in its last month.</summary>
    public static PlanIncomeTax IncomeTaxOf(this PlanPeriodResult result) => result.IncomeTax.ShouldNotBeNull();

    /// <summary>
    /// The fiscal partner's income tax of the year that ends with a result, which a plan with a partner reports in its last
    /// month.
    /// </summary>
    public static PlanIncomeTax PartnerIncomeTaxOf(this PlanPeriodResult result) =>
        result.PartnerIncomeTax.ShouldNotBeNull();

    /// <summary>The pension as the fiscal partner's.</summary>
    public static PensionAccount ForPartner(this PensionAccount pension) => pension with { HeldByPartner = true };
}
