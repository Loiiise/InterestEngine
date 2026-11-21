using InterestEngine.Core;

namespace InterestEngine.Plan;

/// <summary>
/// Saves into a pot from what cash holds above its reserve: a share of it, at most an amount a month, up to a target
/// balance. It is optional: it takes only what is left once the spending and the repayments are paid and the rules before
/// it have had their turn.
/// </summary>
/// <remarks>
/// <para>
/// In every month of its window the rule wants to deposit <see cref="MonthlyAmount"/>, but no more than
/// <see cref="Target"/> minus what the pot holds at that moment. Cash gives <see cref="Share"/> of what it holds above its
/// reserve, up to that; the <see cref="PaidFrom"/> pots give the rest, in order, as far as they hold it. Without an amount
/// or a target the rule wants everything, and cash gives its share.
/// </para>
/// <para>
/// The amount and the target are in money of the first year and follow <see cref="AmountsIndexation"/>. Saving into a loan
/// with a target of 0 pays it off out of what is left, as far as that goes.
/// </para>
/// </remarks>
public sealed record Save : AllocationRule
{
    /// <summary>The pot to save into. It must be one of the plan's accounts.</summary>
    public required PotAccount Account { get; init; }

    /// <summary>
    /// The part of what cash holds above its reserve, when the rule's turn comes, that the rule may take: above 0 and at
    /// most 1. 1 (everything) unless set.
    /// </summary>
    public decimal Share { get; init; } = 1m;

    /// <summary>
    /// The most the rule deposits in a month, in money of the first year. It must be 0 or more; <see langword="null"/> (the
    /// default) means no limit.
    /// </summary>
    public decimal? MonthlyAmount { get; init; }

    /// <summary>
    /// The balance the rule saves the pot up to, in money of the first year: once the pot holds it, the rule deposits
    /// nothing until the pot falls below it again. It must be 0 or more; <see langword="null"/> (the default) means no
    /// target.
    /// </summary>
    public decimal? Target { get; init; }

    /// <summary>
    /// How <see cref="MonthlyAmount"/> and <see cref="Target"/> change from year to year.
    /// <see cref="Indexation.Inflation"/> unless set.
    /// </summary>
    public Indexation AmountsIndexation { get; init; } = Indexation.Inflation;

    /// <summary>
    /// The pots that give what cash can't, in order, each as far as it holds it, such as savings that keep an investment
    /// plan going. It needs a <see cref="MonthlyAmount"/> or a <see cref="Target"/>, and every pot must be one of the
    /// plan's accounts, other than <see cref="Account"/>, and appear once. None unless set.
    /// </summary>
    public IReadOnlyList<PotAccount> PaidFrom { get; init; } = [];
}
