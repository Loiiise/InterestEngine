using System.Text.Json.Serialization;
using InterestEngine.Core;
using InterestEngine.Loan;
using InterestEngine.Tax;

namespace InterestEngine.Runner;

/// <summary>
/// An account of the plan: a pot, a loan with a term, a debt without one, or a pension. Rules, milestones and the
/// withdrawals refer to it by its <see cref="Id"/>, so its name can change freely.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(PotSetting), "pot")]
[JsonDerivedType(typeof(LoanAccountSetting), "loan")]
[JsonDerivedType(typeof(DebtSetting), "debt")]
[JsonDerivedType(typeof(PensionAccountSetting), "pension")]
public abstract class AccountSetting
{
    /// <summary>The id the plan refers to it by; required, and unique among the accounts and milestones.</summary>
    public string Id { get; set; } = "";

    /// <summary>The name a page shows; required, and unique among the accounts and mortgages.</summary>
    public string Name { get; set; } = "";
}

/// <summary>A pot of savings or investments.</summary>
public sealed class PotSetting : AccountSetting
{
    /// <summary>What it holds at the start; never negative (a debt is a <see cref="DebtSetting"/>).</summary>
    public decimal StartingBalance { get; set; }

    /// <summary>The interest or return per year.</summary>
    public RateSetting Return { get; set; } = new() { Minimum = 0.01m, Maximum = 0.03m };

    /// <summary>What it counts as for the taxes on capital in a taxed plan; <see langword="null"/> leaves it untaxed.</summary>
    public AssetClass? AssetClass { get; set; } = Tax.AssetClass.Savings;
}

/// <summary>A loan with a term or a fixed payment of its own, such as a personal loan or a car loan. It pays itself from cash.</summary>
public sealed class LoanAccountSetting : AccountSetting
{
    /// <summary>What is still owed at the start of the plan; above zero. The term counts from the start too.</summary>
    public decimal Principal { get; set; }

    /// <summary>The interest per year.</summary>
    public RateSetting InterestRate { get; set; } = new() { Minimum = 0.07m, Maximum = 0.07m };

    /// <summary>How it is paid back; an annuity unless set.</summary>
    public LoanRepaymentType RepaymentType { get; set; } = LoanRepaymentType.Annuity;

    /// <summary>The term in months, for every repayment type but a fixed payment.</summary>
    public int TermInMonths { get; set; } = 60;

    /// <summary>The monthly payment of a <see cref="LoanRepaymentType.FixedPayment"/> loan; ignored for the others.</summary>
    public decimal? Payment { get; set; }

    /// <summary>How the yearly rate converts to a monthly one; effective (the JKP) unless set.</summary>
    public AnnualRateConvention RateConvention { get; set; } = AnnualRateConvention.Effective;
}

/// <summary>
/// A debt without a term, such as a revolving credit or a debt to family: a pot below zero that a fixed monthly
/// repayment pays off.
/// </summary>
public sealed class DebtSetting : AccountSetting
{
    /// <summary>What is owed at the start; above zero.</summary>
    public decimal Owed { get; set; }

    /// <summary>The interest per year; a fixed 0 % unless set.</summary>
    public RateSetting InterestRate { get; set; } = new();

    /// <summary>What is repaid every month, in money of the first year; above zero. It never pays more than is owed.</summary>
    public decimal MonthlyRepayment { get; set; }

    /// <summary>How the repayment changes each year; it stays the same unless set.</summary>
    public GrowthSetting RepaymentGrowth { get; set; } = new() { Kind = GrowthKind.Stays };
}

/// <summary>A private pension (<i>lijfrente</i>) running from the first plan year. The plan's rules pay into it.</summary>
public sealed class PensionAccountSetting : AccountSetting
{
    /// <summary>What it holds at the start; never negative.</summary>
    public decimal StartingBalance { get; set; }

    /// <summary>The return per year.</summary>
    public RateSetting Return { get; set; } = new() { Minimum = 0.02m, Maximum = 0.08m };

    /// <summary>The plan years of saving, from 0 to <see cref="SettingsLimits.MaximumYears"/>.</summary>
    public int AccumulationYears { get; set; } = 25;

    /// <summary>The plan years of payouts after them, from 1 to <see cref="SettingsLimits.MaximumYears"/>.</summary>
    public int PayoutYears { get; set; } = 20;

    /// <summary>
    /// Whether the fiscal partner holds it, which in a taxed plan needs a partner. An untaxed plan ignores it, as only the
    /// taxes tell the partners apart.
    /// </summary>
    public bool HeldByPartner { get; set; }
}
