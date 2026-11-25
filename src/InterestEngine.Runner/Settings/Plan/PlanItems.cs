using InterestEngine.Tax;

namespace InterestEngine.Runner;

/// <summary>The plan's current account: every income comes in here and every expense goes out.</summary>
public sealed class CashSetting
{
    /// <summary>The interest per year; a fixed 0 % unless set. It is also charged when cash goes below zero.</summary>
    public RateSetting InterestRate { get; set; } = new();

    /// <summary>What cash keeps before any rule saves or contributes; never negative.</summary>
    public decimal Reserve { get; set; }

    /// <summary>How the reserve changes each year; it rises with prices unless set.</summary>
    public GrowthSetting ReserveGrowth { get; set; } = new();

    /// <summary>What cash counts as for the taxes on capital in a taxed plan; <see langword="null"/> leaves it untaxed.</summary>
    public AssetClass? AssetClass { get; set; }
}

/// <summary>One taxpayer of the household: the first one ("you") or the fiscal partner.</summary>
public sealed class TaxpayerSetting
{
    /// <summary>The taxpayer's own gross incomes.</summary>
    public List<IncomeSetting> Incomes { get; set; } = [];

    /// <summary>The first calendar year at the state pension age; <see langword="null"/> for never.</summary>
    public int? StatePensionYear { get; set; }

    /// <summary>Pension built up elsewhere each year (factor A), which lowers the room to deduct (<i>jaarruimte</i>).</summary>
    public decimal PensionAccrual { get; set; }
}

/// <summary>
/// An income or an expense of the plan's cash flow: an amount per month in money of the first year, how it grows, and
/// when it applies.
/// </summary>
public sealed class CashFlowSetting
{
    /// <summary>The name a page shows; required.</summary>
    public string Name { get; set; } = "";

    /// <summary>The amount per month, in money of the first year; never negative.</summary>
    public decimal MonthlyAmount { get; set; }

    /// <summary>How the amount changes each year; it rises with prices unless set.</summary>
    public GrowthSetting Growth { get; set; } = new();

    /// <summary>
    /// A monthly amount in today's money the item grows to over a number of years, such as a salary that rises and then
    /// levels off; <see langword="null"/> for none. An item with a real target rises with prices.
    /// </summary>
    public RealTargetSetting? RealTarget { get; set; }

    /// <summary>The first month it applies in; the start unless set.</summary>
    public MomentSetting From { get; set; } = new();

    /// <summary>The month it stops before; never unless set.</summary>
    public MomentSetting Until { get; set; } = new() { Kind = MomentKind.Never };
}

/// <summary>What a cash flow item grows to: a monthly amount in today's money, reached after a number of yearly raises.</summary>
public sealed class RealTargetSetting
{
    /// <summary>The monthly amount it reaches, in money of the first year; above zero.</summary>
    public decimal MonthlyAmount { get; set; }

    /// <summary>The yearly raises it takes to get there; at least 1.</summary>
    public int Years { get; set; } = 1;
}

/// <summary>
/// The start of a month, as a page picks it: the start of the plan, a month of a calendar year, the first month of a
/// calendar year, the month a milestone is reached, or never.
/// </summary>
public sealed class MomentSetting
{
    /// <summary>Which kind of moment; the start of the plan unless set.</summary>
    public MomentKind Kind { get; set; } = MomentKind.Start;

    /// <summary>The calendar year of a <see cref="MomentKind.Month"/> or a <see cref="MomentKind.Year"/>; not before the plan's start year.</summary>
    public int Year { get; set; }

    /// <summary>The month of the year of a <see cref="MomentKind.Month"/>, from 1 to 12.</summary>
    public int Month { get; set; } = 1;

    /// <summary>The id of the milestone of a <see cref="MomentKind.Milestone"/>.</summary>
    public string? MilestoneId { get; set; }
}

/// <summary>The kinds of moments a page can pick.</summary>
public enum MomentKind
{
    /// <summary>The first month of the plan.</summary>
    Start,

    /// <summary>A month of a calendar year.</summary>
    Month,

    /// <summary>January of a calendar year.</summary>
    Year,

    /// <summary>The month a milestone is reached; in a run that never reaches it, it never comes.</summary>
    Milestone,

    /// <summary>Never.</summary>
    Never,
}
