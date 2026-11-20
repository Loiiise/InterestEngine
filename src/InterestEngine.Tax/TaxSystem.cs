using InterestEngine.Core;

namespace InterestEngine.Tax;

/// <summary>
/// The taxes of one country over time: an income tax, the rules for the own home, the taxes on capital per kind of
/// asset, the deductible part of a pension contribution, and how the amounts follow prices.
/// </summary>
/// <remarks>
/// <para>
/// Every rule says the calendar years it applies in, so one system holds a whole timeline: the current figures and the
/// changes already decided. A ready-made system such as <see cref="Netherlands"/> is an instance like any other; change
/// one with <c>with</c>, on the system and on its rules, or build another from scratch.
/// </para>
/// <para>
/// Every amount in it is in money of the first year of a calculation and follows <see cref="AmountsIndexation"/> after
/// that; the rates stay as they are.
/// </para>
/// </remarks>
public sealed partial record TaxSystem
{
    /// <summary>
    /// The income tax, such as box 1, as rules over time that don't overlap. In a year without a rule there is no income
    /// tax. None unless set.
    /// </summary>
    public IReadOnlyList<IncomeTax> IncomeTax { get; init; } = [];

    /// <summary>
    /// The income tax from the state pension age on, as rules over time that don't overlap. Empty (the default) means
    /// <see cref="IncomeTax"/> applies at every age.
    /// </summary>
    public IReadOnlyList<IncomeTax> IncomeTaxFromStatePensionAge { get; init; } = [];

    /// <summary>
    /// How the own home counts in the income tax, as rules over time that don't overlap. In a year without a rule the home
    /// plays no part. None unless set.
    /// </summary>
    public IReadOnlyList<OwnHomeTax> OwnHome { get; init; } = [];

    /// <summary>The taxes on savings, as rules over time that may overlap: every rule that applies is charged.</summary>
    public IReadOnlyList<CapitalTax> Savings { get; init; } = [];

    /// <summary>The taxes on investments, as rules over time that may overlap: every rule that applies is charged.</summary>
    public IReadOnlyList<CapitalTax> Investments { get; init; } = [];

    /// <summary>
    /// The taxes on real estate other than the own home, as rules over time that may overlap: every rule that applies is
    /// charged.
    /// </summary>
    public IReadOnlyList<CapitalTax> RealEstate { get; init; } = [];

    /// <summary>
    /// How much of a pension contribution can be deducted from the income in a year, such as the Dutch jaarruimte: a
    /// formula in money of the first year of the calculation, which the engine indexes with the tax amounts. A negative
    /// limit counts as 0. <see langword="null"/> (the default) makes every contribution deductible in full.
    /// </summary>
    public Func<DeductionLimitContext, decimal>? PensionDeductionLimit { get; init; }

    /// <summary>
    /// How every amount of the rules follows prices from year to year. <see cref="Indexation.Inflation"/> unless set, as
    /// most brackets and allowances are indexed.
    /// </summary>
    public Indexation AmountsIndexation { get; init; } = Indexation.Inflation;

    /// <summary>
    /// The income tax rule that applies in a calendar year: from <see cref="IncomeTaxFromStatePensionAge"/> at the state
    /// pension age when it has rules, and from <see cref="IncomeTax"/> otherwise.
    /// </summary>
    /// <param name="year">The calendar year.</param>
    /// <param name="atStatePensionAge">Whether the taxpayer has reached the state pension age.</param>
    /// <returns>The rule, or <see langword="null"/> when none applies.</returns>
    public IncomeTax? IncomeTaxIn(int year, bool atStatePensionAge = false) => throw new NotImplementedException();

    /// <summary>The rules for the own home that apply in a calendar year.</summary>
    /// <param name="year">The calendar year.</param>
    /// <returns>The rules, or <see langword="null"/> when none apply.</returns>
    public OwnHomeTax? OwnHomeIn(int year) => throw new NotImplementedException();

    /// <summary>The taxes on a kind of asset: <see cref="Savings"/>, <see cref="Investments"/> or <see cref="RealEstate"/>.</summary>
    /// <param name="assetClass">The kind of asset.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="assetClass"/> is not a defined value.</exception>
    public IReadOnlyList<CapitalTax> CapitalTaxes(AssetClass assetClass) => throw new NotImplementedException();

    /// <summary>Checks every rule of the system.</summary>
    /// <param name="paramName">The name of the parameter the system came in, for the exceptions.</param>
    /// <exception cref="ArgumentException">
    /// A list or a rule in it is <see langword="null"/>; a rule's first year is after its last; two income tax rules, or
    /// two own-home rules, apply in the same year; or a capital tax has a setting its base doesn't use, or lacks the
    /// deemed return its base needs.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A year is less than 1; a tariff rate is not from 0 to 1; a deemed return or imputed rent rate is negative; an
    /// allowance, loss threshold or credit amount is negative; a share or maximum rate of the own-home rules is not from
    /// 0 to 1; or a credit basis or capital tax base is not a defined value.
    /// </exception>
    public void Validate(string? paramName = null) => throw new NotImplementedException();
}
