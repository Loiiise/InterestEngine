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
/// <para>
/// When the rules change, the cost basis and the losses of every rule carry on: a change of rules gives no step-up of
/// the cost basis. The position doesn't keep the taxable amount of a settlement; <see cref="CapitalTax.Calculate"/>
/// gives it for the figures of a year.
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
    public static CapitalTaxPosition Open(decimal balance) => new() { CostBasis = balance };

    /// <summary>
    /// Starts a tax year: remembers its opening balance, clears the figures of the year before, and multiplies
    /// <see cref="AmountsIndex"/> by <paramref name="indexFactor"/>.
    /// </summary>
    /// <param name="openingBalance">The balance at the start of the year, before its first deposit or withdrawal.</param>
    /// <param name="indexFactor">
    /// How much the tax amounts grow this year: 1 in the first year, and the factor of
    /// <see cref="TaxSystem.AmountsIndexation"/> in later ones.
    /// </param>
    public CapitalTaxPosition StartYear(decimal openingBalance, decimal indexFactor) => this with
    {
        AmountsIndex = AmountsIndex * indexFactor,
        YearOpeningBalance = openingBalance,
        YearNetDeposits = 0m,
        YearRealizedGain = 0m,
    };

    /// <summary>
    /// Records a deposit or a withdrawal. A deposit adds to the cost basis. A withdrawal sells its share of what the pot
    /// holds, all of it at most and nothing when the pot holds nothing: the same share of the cost basis goes with it,
    /// and the rest of the withdrawal is a realized gain, or a loss.
    /// </summary>
    /// <param name="amount">The deposit (positive) or withdrawal (negative).</param>
    /// <param name="balanceBefore">What the pot held just before it.</param>
    public CapitalTaxPosition Adjust(decimal amount, decimal balanceBefore)
    {
        if (amount >= 0m)
        {
            return this with { CostBasis = CostBasis + amount, YearNetDeposits = YearNetDeposits + amount };
        }

        var (costSold, valueSold) = Sell(-amount, balanceBefore);
        return this with
        {
            CostBasis = CostBasis - costSold,
            YearNetDeposits = YearNetDeposits + amount,
            YearRealizedGain = YearRealizedGain + (valueSold - costSold),
        };
    }

    /// <summary>
    /// Records a tax paid from the pot. Like a withdrawal it takes its share of the cost basis, so what stays keeps its
    /// own cost, and it counts as a withdrawal of the year; but its gain is not realized.
    /// </summary>
    /// <param name="amount">The tax paid, 0 or more.</param>
    /// <param name="balanceBefore">What the pot held just before it.</param>
    public CapitalTaxPosition PayTax(decimal amount, decimal balanceBefore)
    {
        var (costSold, _) = Sell(amount, balanceBefore);
        return this with { CostBasis = CostBasis - costSold, YearNetDeposits = YearNetDeposits - amount };
    }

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
    public CapitalTaxSettlement SettleHoldings(IReadOnlyList<CapitalTax> rules, int year, decimal balance)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var figures = new CapitalTaxYear
        {
            OpeningBalance = YearOpeningBalance,
            Return = balance - YearOpeningBalance - YearNetDeposits,
        };
        var (tax, losses) = Settle(rules, year, figures, onHoldings: true);
        return new CapitalTaxSettlement(tax, (this with { LossesCarriedForward = losses }).PayTax(tax, balance));
    }

    /// <summary>
    /// Settles the taxes on the gains realized in a tax year: those of the rules that apply in the year and tax the
    /// <see cref="CapitalTaxBase.RealizedGain"/>. The tax is paid out of what was withdrawn, so the cost basis stays as it
    /// is; the realized gain of the year is cleared.
    /// </summary>
    /// <param name="rules">The capital taxes of the pot, in the same order at every settlement.</param>
    /// <param name="year">The calendar year.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rules"/> is <see langword="null"/>.</exception>
    public CapitalTaxSettlement SettleGains(IReadOnlyList<CapitalTax> rules, int year)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var (tax, losses) = Settle(rules, year, new CapitalTaxYear { RealizedGain = YearRealizedGain }, onHoldings: false);
        return new CapitalTaxSettlement(tax, this with { LossesCarriedForward = losses, YearRealizedGain = 0m });
    }

    /// <summary>
    /// The tax still to pay on gains if the whole pot were withdrawn now (latente belastingclaim): what the rules that
    /// apply in the year and tax the <see cref="CapitalTaxBase.RealizedGain"/> would charge on the gain realized this
    /// year plus the gain not realized yet, with their allowance and losses. 0 without such rules.
    /// </summary>
    /// <param name="rules">The capital taxes of the pot, in the same order at every settlement.</param>
    /// <param name="year">The calendar year.</param>
    /// <param name="balance">The balance now.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rules"/> is <see langword="null"/>.</exception>
    public decimal DeferredTax(IReadOnlyList<CapitalTax> rules, int year, decimal balance)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var gain = YearRealizedGain + (balance - CostBasis);
        return Settle(rules, year, new CapitalTaxYear { RealizedGain = gain }, onHoldings: false).Tax;
    }

    /// <summary>
    /// The cost and the value a withdrawal sells: its share of what the pot holds, all of it at most, and nothing when
    /// the pot holds nothing.
    /// </summary>
    private (decimal Cost, decimal Value) Sell(decimal withdrawal, decimal balanceBefore)
    {
        if (withdrawal <= 0m || balanceBefore <= 0m)
        {
            return (0m, 0m);
        }

        return withdrawal >= balanceBefore
            ? (CostBasis, balanceBefore)
            : (CostBasis * withdrawal / balanceBefore, withdrawal);
    }

    /// <summary>
    /// The tax of the rules that apply in the year and tax what the pot holds (or, when <paramref name="onHoldings"/>
    /// is <see langword="false"/>, its realized gains), and the losses every rule carries forward after it.
    /// </summary>
    private (decimal Tax, decimal[] Losses) Settle(
        IReadOnlyList<CapitalTax> rules,
        int year,
        CapitalTaxYear figures,
        bool onHoldings)
    {
        var losses = new decimal[Math.Max(rules.Count, LossesCarriedForward.Count)];
        for (var rule = 0; rule < LossesCarriedForward.Count; rule++)
        {
            losses[rule] = LossesCarriedForward[rule];
        }

        var tax = 0m;
        for (var rule = 0; rule < rules.Count; rule++)
        {
            if (rules[rule].IsOnHoldings != onHoldings || !rules[rule].AppliesIn(year))
            {
                continue;
            }

            var result = rules[rule].Calculate(figures, losses[rule], AmountsIndex);
            tax += result.Tax;
            losses[rule] = result.LossesCarriedForward;
        }

        return (tax, losses);
    }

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
