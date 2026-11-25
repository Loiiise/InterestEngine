using InterestEngine.Core;
using InterestEngine.Mortgage;

namespace InterestEngine.Runner;

/// <summary>A home: owned from the start (<see cref="PlanSettings.Homes"/>) or bought by a milestone (<see cref="PurchaseSetting"/>).</summary>
public sealed class HomeSetting
{
    /// <summary>The name a page shows; required, and unique among the homes.</summary>
    public string Name { get; set; } = "";

    /// <summary>What it is worth in the first year, or its price for a purchase, in money of the first year; never negative.</summary>
    public decimal Value { get; set; }

    /// <summary>How its value changes each year; it rises with prices unless set.</summary>
    public GrowthSetting ValueGrowth { get; set; } = new();

    /// <summary>Whether it is lived in; true unless set. A plan has one such home at most.</summary>
    public bool IsOwnHome { get; set; } = true;

    /// <summary>The running costs per year (maintenance, insurance, OZB), as a share of its value; never negative.</summary>
    public decimal YearlyCostShare { get; set; }

    /// <summary>Its mortgages.</summary>
    public List<MortgageSetting> Mortgages { get; set; } = [];
}

/// <summary>A mortgage of a home.</summary>
public sealed class MortgageSetting
{
    /// <summary>The name a page shows; required, and unique among the accounts and mortgages.</summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// For a home owned from the start, what is still owed (required). For a purchase, what it borrows in money of the
    /// first year; exactly one mortgage of a purchase leaves it unset and borrows the rest of the price.
    /// </summary>
    public decimal? Principal { get; set; }

    /// <summary>How the main loan part is paid back; an annuity unless set.</summary>
    public MortgageRepaymentType RepaymentType { get; set; } = MortgageRepaymentType.Annuity;

    /// <summary>The agreed rate per year, for the first fixed-rate period.</summary>
    public decimal InterestRate { get; set; } = 0.04m;

    /// <summary>The term in years; 30 unless set. The months count from the mortgage's own first month.</summary>
    public int TermYears { get; set; } = 30;

    /// <summary>The fixed-rate period in months; <see langword="null"/> keeps the agreed rate for the whole term.</summary>
    public int? FixedRateMonths { get; set; }

    /// <summary>The rate when a fixed-rate period ends; <see langword="null"/> fixes it again at the agreed rate.</summary>
    public RateSetting? FollowUpRate { get; set; }

    /// <summary>The months its interest is deductible; <see langword="null"/> for the engine's default.</summary>
    public int? InterestDeductionMonths { get; set; }

    /// <summary>Other loan parts at the same lender.</summary>
    public List<MortgagePartSetting> AdditionalParts { get; set; } = [];

    /// <summary>How the yearly rates convert to monthly ones; nominal (÷ 12) unless set.</summary>
    public AnnualRateConvention RateConvention { get; set; } = AnnualRateConvention.Nominal;
}
