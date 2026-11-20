namespace InterestEngine.Tax;

/// <summary>
/// What the capital taxes on one pot remember through a calculation: its cost basis, the losses each rule carries
/// forward, how much the tax amounts have grown, and the figures of the tax year so far.
/// </summary>
/// <remarks>
/// <para>
/// An engine with a pot carries it from period to period in its results, so the engine itself keeps no state of a
/// calculation. Every change returns a new position. A pot starts with <see cref="Open"/>, and every tax year goes:
/// <see cref="StartYear"/> at its start, <see cref="Adjust"/> for every deposit and withdrawal, and at its end
/// <see cref="SettleHoldings"/> before the withdrawals of that moment and <see cref="SettleGains"/> after them.
/// </para>
/// <para>
/// Every amount is in money of the moment, except that the rules' amounts are multiplied by <see cref="AmountsIndex"/>.
/// Two positions are equal when all their figures are, with the losses in the same order.
/// </para>
/// </remarks>
public sealed record CapitalTaxPosition
{
    /// <summary>
    /// What the pot holds cost: a deposit adds to it, and a withdrawal takes its share of it (average cost).
    /// </summary>
    public decimal CostBasis { get; init; }

    /// <summary>How much the tax amounts have grown since the first year of the calculation; 1 in the first year.</summary>
    public decimal AmountsIndex { get; init; } = 1m;

    /// <summary>The balance at the start of the tax year.</summary>
    public decimal YearOpeningBalance { get; init; }

    /// <summary>The deposits minus the withdrawals of the tax year so far, taxes paid from the pot included.</summary>
    public decimal YearNetDeposits { get; init; }

    /// <summary>The gains minus the losses realized by the withdrawals of the tax year so far.</summary>
    public decimal YearRealizedGain { get; init; }

    /// <summary>
    /// The losses each rule carries forward, in the order of the rules the settlements were given; a missing one is 0.
    /// </summary>
    public IReadOnlyList<decimal> LossesCarriedForward { get; init; } = [];

    /// <summary>
    /// The position of a pot that starts with a balance: what it holds counts as its cost basis, so it has no gain yet.
    /// Start its first year with <see cref="StartYear"/>.
    /// </summary>
    /// <param name="balance">The balance the pot starts with.</param>
    public static CapitalTaxPosition Open(decimal balance) => throw new NotImplementedException();

    /// <summary>
    /// Starts a tax year: remembers its opening balance, clears the figures of the year before, and multiplies
    /// <see cref="AmountsIndex"/> by <paramref name="indexFactor"/>.
    /// </summary>
    /// <param name="openingBalance">The balance at the start of the year, before its first deposit or withdrawal.</param>
    /// <param name="indexFactor">
    /// How much the tax amounts grow this year: 1 in the first year, and the factor of
    /// <see cref="TaxSystem.AmountsIndexation"/> in later ones.
    /// </param>
    public CapitalTaxPosition StartYear(decimal openingBalance, decimal indexFactor) =>
        throw new NotImplementedException();

    /// <summary>
    /// Records a deposit or a withdrawal. A deposit adds to the cost basis. A withdrawal sells its share of what the pot
    /// holds, all of it at most and nothing when the pot holds nothing: the same share of the cost basis goes with it,
    /// and the rest of the withdrawal is a realized gain, or a loss.
    /// </summary>
    /// <param name="amount">The deposit (positive) or withdrawal (negative).</param>
    /// <param name="balanceBefore">What the pot held just before it.</param>
    public CapitalTaxPosition Adjust(decimal amount, decimal balanceBefore) => throw new NotImplementedException();

    /// <summary>
    /// Records a tax paid from the pot. Like a withdrawal it takes its share of the cost basis, so what stays keeps its
    /// own cost, and it counts as a withdrawal of the year; but its gain is not realized.
    /// </summary>
    /// <param name="amount">The tax paid, 0 or more.</param>
    /// <param name="balanceBefore">What the pot held just before it.</param>
    public CapitalTaxPosition PayTax(decimal amount, decimal balanceBefore) => throw new NotImplementedException();

    /// <summary>
    /// Settles the taxes on what the pot holds at the end of a tax year: those of the rules that apply in the year and
    /// tax <see cref="CapitalTaxBase.Wealth"/>, a <see cref="CapitalTaxBase.DeemedReturn"/> or the
    /// <see cref="CapitalTaxBase.ActualReturn"/>. The tax is paid from the pot: the position returned has the payment
    /// recorded.
    /// </summary>
    /// <param name="rules">The capital taxes of the pot, in the same order at every settlement.</param>
    /// <param name="year">The calendar year.</param>
    /// <param name="balance">The balance now, before the tax and before the withdrawals of this moment.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rules"/> is <see langword="null"/>.</exception>
    public CapitalTaxSettlement SettleHoldings(IReadOnlyList<CapitalTax> rules, int year, decimal balance) =>
        throw new NotImplementedException();

    /// <summary>
    /// Settles the taxes on the gains realized in a tax year: those of the rules that apply in the year and tax the
    /// <see cref="CapitalTaxBase.RealizedGain"/>. The tax is paid out of what was withdrawn, so the cost basis stays as it
    /// is; the realized gain of the year is cleared.
    /// </summary>
    /// <param name="rules">The capital taxes of the pot, in the same order at every settlement.</param>
    /// <param name="year">The calendar year.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rules"/> is <see langword="null"/>.</exception>
    public CapitalTaxSettlement SettleGains(IReadOnlyList<CapitalTax> rules, int year) =>
        throw new NotImplementedException();

    /// <summary>
    /// The tax still to pay on gains if the whole pot were withdrawn now (latente belastingclaim): what the rules that
    /// apply in the year and tax the <see cref="CapitalTaxBase.RealizedGain"/> would charge on the gain realized this
    /// year plus the gain not realized yet, with their allowance and losses. 0 without such rules.
    /// </summary>
    /// <param name="rules">The capital taxes of the pot, in the same order at every settlement.</param>
    /// <param name="year">The calendar year.</param>
    /// <param name="balance">The balance now.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rules"/> is <see langword="null"/>.</exception>
    public decimal DeferredTax(IReadOnlyList<CapitalTax> rules, int year, decimal balance) =>
        throw new NotImplementedException();

    /// <inheritdoc />
    public bool Equals(CapitalTaxPosition? other) =>
        other is not null
        && (ReferenceEquals(this, other)
            || (CostBasis == other.CostBasis
                && AmountsIndex == other.AmountsIndex
                && YearOpeningBalance == other.YearOpeningBalance
                && YearNetDeposits == other.YearNetDeposits
                && YearRealizedGain == other.YearRealizedGain
                && LossesCarriedForward.SequenceEqual(other.LossesCarriedForward)));

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(CostBasis);
        hash.Add(AmountsIndex);
        hash.Add(YearOpeningBalance);
        hash.Add(YearNetDeposits);
        hash.Add(YearRealizedGain);
        foreach (var loss in LossesCarriedForward)
        {
            hash.Add(loss);
        }

        return hash.ToHashCode();
    }
}
