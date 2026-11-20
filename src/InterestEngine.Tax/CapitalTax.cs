namespace InterestEngine.Tax;

/// <summary>
/// A tax on capital over a range of calendar years: on wealth, a deemed return, the actual return or realized gains,
/// above an allowance (drempelbedrag), at the rates of <see cref="Brackets"/>.
/// </summary>
/// <remarks>
/// <para>
/// Every box 3 system the Netherlands had or plans fits it: the vermogensbelasting before 2001 taxes
/// <see cref="CapitalTaxBase.Wealth"/>; 2001 to 2028 tax a <see cref="CapitalTaxBase.DeemedReturn"/>, with
/// <see cref="CounterEvidence"/> since 2023; the bill for 2029 taxes the <see cref="CapitalTaxBase.ActualReturn"/> and,
/// for real estate, the <see cref="CapitalTaxBase.RealizedGain"/>. Box 2 is a realized gain at its own brackets.
/// </para>
/// <para>
/// Every amount is in money of the first year of a calculation and follows <see cref="TaxSystem.AmountsIndexation"/>;
/// the rates stay as they are. Losses are carried forward as they are, without indexation.
/// </para>
/// </remarks>
public sealed record CapitalTax : IYearRange
{
    /// <inheritdoc />
    public int? FromYear { get; init; }

    /// <inheritdoc />
    public int? UntilYear { get; init; }

    /// <summary>What the tax taxes.</summary>
    public required CapitalTaxBase Base { get; init; }

    /// <summary>
    /// The part that stays untaxed (drempelbedrag): of the wealth for <see cref="CapitalTaxBase.Wealth"/> and
    /// <see cref="CapitalTaxBase.DeemedReturn"/> (heffingsvrij vermogen), and of the return or gain for the other bases
    /// (heffingsvrij resultaat). It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal Allowance { get; init; }

    /// <summary>
    /// The deemed return on the wealth above the allowance, for <see cref="CapitalTaxBase.DeemedReturn"/> only: one rate,
    /// or brackets for a return that rises with wealth, as box 3 had from 2017 to 2022. Every rate is 0 or more.
    /// </summary>
    public Brackets DeemedReturn { get; init; } = Brackets.Empty;

    /// <summary>
    /// For <see cref="CapitalTaxBase.DeemedReturn"/> only: when the actual return is lower than the deemed return, the
    /// actual return is taxed instead, without the allowance (tegenbewijsregeling). A negative actual return is taxed as
    /// 0. <see langword="false"/> unless set.
    /// </summary>
    public bool CounterEvidence { get; init; }

    /// <summary>The tariff on the taxable amount. Every rate is from 0 to 1.</summary>
    public required Brackets Brackets { get; init; }

    /// <summary>
    /// For <see cref="CapitalTaxBase.ActualReturn"/> and <see cref="CapitalTaxBase.RealizedGain"/> only: a loss is
    /// carried forward without a time limit and offset against the taxable amounts of later years, after their
    /// allowance. It isn't carried back to earlier years. <see langword="false"/> unless set.
    /// </summary>
    public bool CarryForwardLosses { get; init; }

    /// <summary>
    /// With <see cref="CarryForwardLosses"/>: only the part of a year's loss above this amount is carried forward
    /// (verliesdrempel). It must be 0 or more; 0 unless set.
    /// </summary>
    public decimal LossThreshold { get; init; }

    /// <summary>Calculates the tax of one pot in one year.</summary>
    /// <param name="year">The figures of the year.</param>
    /// <param name="lossesCarriedForward">The losses carried forward from earlier years, 0 or more.</param>
    /// <param name="index">
    /// How much the tax amounts have grown since the first year of the calculation: the allowance, the loss threshold
    /// and every bracket are multiplied by it. 1 in the first year.
    /// </param>
    /// <exception cref="InvalidOperationException"><see cref="Base"/> is not a defined value.</exception>
    public CapitalTaxResult Calculate(CapitalTaxYear year, decimal lossesCarriedForward = 0m, decimal index = 1m)
    {
        var allowance = Allowance * index;
        switch (Base)
        {
            case CapitalTaxBase.Wealth:
            {
                var wealth = Math.Max(0m, year.OpeningBalance - allowance);
                return new CapitalTaxResult(wealth, Brackets.Apply(wealth, index), lossesCarriedForward);
            }

            case CapitalTaxBase.DeemedReturn:
            {
                var deemed = DeemedReturn.Apply(Math.Max(0m, year.OpeningBalance - allowance), index);
                var taxable = CounterEvidence ? Math.Min(deemed, Math.Max(0m, year.Return)) : deemed;
                return new CapitalTaxResult(taxable, Brackets.Apply(taxable, index), lossesCarriedForward);
            }

            case CapitalTaxBase.ActualReturn:
                return OnResult(year.Return, lossesCarriedForward, allowance, index);

            case CapitalTaxBase.RealizedGain:
                return OnResult(year.RealizedGain, lossesCarriedForward, allowance, index);

            default:
                throw new InvalidOperationException("The base is not a defined value.");
        }
    }

    /// <summary>Whether the tax is on what a pot holds, so it is settled before the withdrawals at the end of a year.</summary>
    internal bool IsOnHoldings => Base is not CapitalTaxBase.RealizedGain;

    /// <summary>
    /// The tax on a return or gain: above the allowance, after the losses carried forward; a loss is carried forward
    /// as far as it exceeds the threshold.
    /// </summary>
    private CapitalTaxResult OnResult(decimal result, decimal losses, decimal allowance, decimal index)
    {
        var carried = CarryForwardLosses ? losses : 0m;
        if (result < 0m)
        {
            var lossAboveThreshold = Math.Max(0m, -result - LossThreshold * index);
            return new CapitalTaxResult(0m, 0m, CarryForwardLosses ? carried + lossAboveThreshold : 0m);
        }

        var aboveAllowance = Math.Max(0m, result - allowance);
        var used = Math.Min(aboveAllowance, carried);
        var taxable = aboveAllowance - used;
        return new CapitalTaxResult(taxable, Brackets.Apply(taxable, index), carried - used);
    }
}
