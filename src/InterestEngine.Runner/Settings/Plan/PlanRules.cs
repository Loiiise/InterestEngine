using System.Text.Json.Serialization;

namespace InterestEngine.Runner;

/// <summary>
/// A choice of where money goes, taken in list order every month: saving into a pot or paying into a pension. Spending,
/// the repayments of debts and the payments of loans and mortgages always come first, so they aren't rules.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(SaveSetting), "save")]
[JsonDerivedType(typeof(ContributeSetting), "contribute")]
public abstract class RuleSetting
{
    /// <summary>The first month it applies in; the start unless set.</summary>
    public MomentSetting From { get; set; } = new();

    /// <summary>The month it stops before; never unless set.</summary>
    public MomentSetting Until { get; set; } = new() { Kind = MomentKind.Never };
}

/// <summary>Saving into a pot from what cash holds above the reserve.</summary>
public sealed class SaveSetting : RuleSetting
{
    /// <summary>The id of the pot it saves into.</summary>
    public string AccountId { get; set; } = "";

    /// <summary>The share of what cash holds above the reserve, above 0 and at most 1; all of it unless set.</summary>
    public decimal Share { get; set; } = 1m;

    /// <summary>The most it saves per month, in money of the first year; <see langword="null"/> for no limit.</summary>
    public decimal? MonthlyAmount { get; set; }

    /// <summary>The balance it stops at, in money of the first year; <see langword="null"/> for none.</summary>
    public decimal? Target { get; set; }

    /// <summary>How the amount and the target change each year; they rise with prices unless set.</summary>
    public GrowthSetting AmountsGrowth { get; set; } = new();

    /// <summary>The ids of pots it also takes from when cash falls short; that needs an amount or a target.</summary>
    public List<string> PaidFromIds { get; set; } = [];
}

/// <summary>Paying into a pension in the first month of every plan year of its saving years.</summary>
public sealed class ContributeSetting : RuleSetting
{
    /// <summary>The id of the pension it pays into.</summary>
    public string PensionId { get; set; } = "";

    /// <summary>
    /// What it pays per year, in money of the first year; <see langword="null"/> pays as much as can be deducted (the
    /// <i>jaarruimte</i>), which needs a taxed plan.
    /// </summary>
    public decimal? YearlyAmount { get; set; }

    /// <summary>How the yearly amount changes each year; it rises with prices unless set.</summary>
    public GrowthSetting AmountGrowth { get; set; } = new();

    /// <summary>The ids of pots it also takes from when cash falls short.</summary>
    public List<string> PaidFromIds { get; set; } = [];
}
