using System.Text.Json.Serialization;

namespace InterestEngine.Runner;

/// <summary>
/// A milestone, checked every month in list order: a savings goal or buying a home. Moments refer to it by its
/// <see cref="Id"/>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(GoalSetting), "goal")]
[JsonDerivedType(typeof(PurchaseSetting), "purchase")]
public abstract class MilestoneSetting
{
    /// <summary>The id moments refer to it by; required, and unique among the accounts and milestones.</summary>
    public string Id { get; set; } = "";

    /// <summary>The name a page shows; required, and unique among the milestones.</summary>
    public string Name { get; set; } = "";

    /// <summary>The first month it may be reached in; it can wait for a milestone earlier in the list. The start unless set.</summary>
    public MomentSetting NotBefore { get; set; } = new();
}

/// <summary>A savings goal: some pots together hold at least an amount.</summary>
public sealed class GoalSetting : MilestoneSetting
{
    /// <summary>The ids of the pots that count; at least one, each once.</summary>
    public List<string> AccountIds { get; set; } = [];

    /// <summary>The amount, in money of the first year; never negative.</summary>
    public decimal Amount { get; set; }

    /// <summary>How the amount changes each year; it rises with prices unless set.</summary>
    public GrowthSetting AmountGrowth { get; set; } = new();
}

/// <summary>Buying a home, once some pots hold the own funds: the down payment and the costs (<i>kosten koper</i>).</summary>
public sealed class PurchaseSetting : MilestoneSetting
{
    /// <summary>The home it buys, with its price as its value, and its mortgages.</summary>
    public HomeSetting Home { get; set; } = new();

    /// <summary>The down payment, as a share of the price, from 0 to 1. Without mortgages it must be 1.</summary>
    public decimal DownPaymentShare { get; set; }

    /// <summary>The costs of buying, as a share of the price; never negative.</summary>
    public decimal CostsShare { get; set; }

    /// <summary>The ids of the pots the own funds are taken from, in order, each once.</summary>
    public List<string> PaidFromIds { get; set; } = [];
}
