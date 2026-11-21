namespace InterestEngine.Plan;

/// <summary>
/// A milestone that buys a home: it is reached once the pots it pays from hold the own funds, the down payment and the
/// costs together. At the start of that month those pots pay the own funds, in order, the mortgages of the home borrow the
/// rest of the price, and the home counts towards net worth.
/// </summary>
/// <remarks>
/// <para>
/// The price is the <see cref="Home.Value"/> of the home, which follows its <see cref="Home.ValueIndexation"/> from the
/// first year on, so a home bought later costs more after inflation. The down payment goes into the home; the costs, such
/// as the transfer tax and the notary (kosten koper), are spent.
/// </para>
/// <para>
/// Every mortgage of the home with a <see cref="MortgageAccount.Principal"/> borrows that amount, in money of the first
/// year, so it follows the value of the home too; the one without borrows the rest of the price. Every mortgage counts its
/// months from the purchase. Buying an own home stops the rent.
/// </para>
/// </remarks>
public sealed record HomePurchase : Milestone
{
    /// <summary>The home to buy, with its mortgages. It must not also be one of <see cref="PlanOptions.Homes"/>.</summary>
    public required Home Home { get; init; }

    /// <summary>
    /// The part of the price paid from own funds rather than borrowed, from 0 to 1: 0 unless set. A home without mortgages
    /// is paid in full, so it needs 1.
    /// </summary>
    public decimal DownPaymentShare { get; init; }

    /// <summary>
    /// The costs of buying (kosten koper), as a part of the price, paid from own funds besides the down payment. It must be
    /// 0 or more; 0 unless set.
    /// </summary>
    public decimal CostsShare { get; init; }

    /// <summary>
    /// The pots that pay the own funds, in order, each as far as it holds them: every pot one of the plan's accounts, and
    /// named once. None unless set, which only works for a purchase without own funds.
    /// </summary>
    public IReadOnlyList<PotAccount> PaidFrom { get; init; } = [];
}
