using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.Pension;

/// <summary>
/// The engine of one route of a pension calculation, the pension pot or the alternative: what the pot holds, its
/// return, a contribution at the start of every accumulation year and a payout at the end of every payout year. The
/// alternative of a taxed pension also pays the capital taxes of its asset class.
/// </summary>
/// <remarks>
/// The <see cref="PensionCalculator"/> passes in every year's return and inflation, as fixed rates in a
/// <see cref="PeriodInput"/>, so both routes share the rates the calculator picked once. The pension pot plans its own
/// contributions, so one engine runs the pension pot of every simulation. The alternative takes the contribution the
/// calculator works out for it, so every simulation has an engine of its own for it. Neither keeps the state of a
/// calculation: what the capital taxes remember is carried in the results.
/// </remarks>
internal sealed class PotCalculator : InterestEngineBase<PotPeriodResult>
{
    private readonly Func<int, decimal>? _contributionOf;
    private readonly IReadOnlyList<CapitalTax>? _capitalTaxes;

    /// <summary>Creates the engine of the pension pot, which plans its own contributions and pays no capital tax.</summary>
    /// <param name="options">The plan of contributions and payouts, as the calculator checked it.</param>
    public PotCalculator(PensionOptions options)
        : this(options, contributionOf: null, capitalTaxes: null)
    {
    }

    /// <summary>
    /// Creates the engine of the alternative, which takes the contribution of every accumulation year from the calculator
    /// and, when the pension is taxed, pays the capital taxes of <see cref="PensionOptions.AlternativeAssetClass"/>.
    /// </summary>
    /// <param name="options">The plan of contributions and payouts, as the calculator checked it.</param>
    /// <param name="contributionOf">The contribution of an accumulation year, by the number of the year.</param>
    public PotCalculator(PensionOptions options, Func<int, decimal> contributionOf)
        : this(options, contributionOf, options.Taxation?.System.CapitalTaxes(options.AlternativeAssetClass))
    {
    }

    private PotCalculator(
        PensionOptions options,
        Func<int, decimal>? contributionOf,
        IReadOnlyList<CapitalTax>? capitalTaxes)
        : base(new InterestEngineOptions { Period = Period.Year, InterestRate = default })
    {
        Options = options;
        _contributionOf = contributionOf;
        _capitalTaxes = capitalTaxes;
    }

    /// <summary>The plan of contributions and payouts, as the calculator checked it.</summary>
    public PensionOptions Options { get; }

    /// <summary>
    /// Creates the engine of a pension pot whose contributions come from the caller of the calculator; like the pot that
    /// plans its own, it pays no capital tax.
    /// </summary>
    /// <param name="options">The plan of payouts, as the calculator checked it.</param>
    /// <param name="contributionOf">The contribution of an accumulation year, by the number of the year.</param>
    public static PotCalculator PensionPotOf(PensionOptions options, Func<int, decimal> contributionOf) =>
        new(options, contributionOf, capitalTaxes: null);

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context)
    {
        if (_capitalTaxes is not null)
        {
            var taxed = Taxed(context, _capitalTaxes);
            return new PeriodAdjustment(AtStart: taxed.Contribution, AtEnd: taxed.AtEnd);
        }

        var year = context.PeriodNumber;
        if (year <= Options.AccumulationYears)
        {
            return new PeriodAdjustment(AtStart: Contribution(context), AtEnd: 0m);
        }

        // What the pot holds and what that comes to with the year's return, worked out the way the engine calculates the
        // year, so paying out everything leaves exactly nothing. Adjustments passed in for the end of the year don't
        // count. A pot of nothing or less pays nothing.
        var balance = context.OpeningBalance + context.PassedInAdjustment.AtStart;
        var available = balance + balance * context.InterestRate;
        if (available <= 0m)
        {
            return PeriodAdjustment.None;
        }

        return new PeriodAdjustment(AtStart: 0m, AtEnd: -Payout(year, balance, context.InterestRate, available));
    }

    /// <inheritdoc />
    protected override PotPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled)
    {
        // A tax paid from the pot is part of what was scheduled at the end, so a taxed year works its payout out again.
        TaxedYear? taxed = _capitalTaxes is null ? null : Taxed(context, _capitalTaxes);

        // The contribution is made at the start of the year and the payout at its end, so each is deflated by the price
        // index of its moment, like the adjustments. The taxes are paid at the end too.
        var contribution = scheduled.AtStart;
        var payout = taxed?.Payout ?? -scheduled.AtEnd;
        var netPayout = payout - (taxed?.GainsTax ?? 0m);
        var contributed = new Amount(contribution, contribution / (context.Previous?.PriceIndex ?? 1m));
        var paidOut = new Amount(payout, payout / result.PriceIndex);
        var paidOutNet = new Amount(netPayout, netPayout / result.PriceIndex);

        var previous = (PotPeriodResult?)context.Previous;
        var figures = new PotPeriodResult(result)
        {
            Contribution = contributed,
            Payout = paidOut,
            TotalContributions = Add(previous?.TotalContributions, contributed),
            TotalPayouts = Add(previous?.TotalPayouts, paidOut),
            NetPayout = paidOutNet,
            TotalNetPayouts = Add(previous?.TotalNetPayouts, paidOutNet),
        };
        if (taxed is not { } year)
        {
            return figures;
        }

        var tax = year.HoldingsTax + year.GainsTax;
        var taxPaid = new Amount(tax, tax / result.PriceIndex);
        var deferred = year.Position.DeferredTax(_capitalTaxes!, year.CalendarYear, result.ClosingBalance.Nominal);
        return figures with
        {
            Tax = taxPaid,
            TotalTax = Add(previous?.TotalTax, taxPaid),
            DeferredTax = new Amount(deferred, deferred / result.PriceIndex),
            TaxPosition = year.Position,
        };
    }

    /// <summary>
    /// A year of the alternative of a taxed pension, worked out the way the engine calculates it: the contribution and the
    /// return; at the end a tax on what the pot holds, paid from it, then the adjustments passed in and the payout; and
    /// the tax on the gains the year realized, paid out of the payout.
    /// </summary>
    /// <param name="context">The year.</param>
    /// <param name="rules">The capital taxes of the alternative's asset class.</param>
    private TaxedYear Taxed(PeriodContext context, IReadOnlyList<CapitalTax> rules)
    {
        var taxation = Options.Taxation!;
        var number = context.PeriodNumber;
        var calendarYear = taxation.CalendarYear(number);
        var previous = (PotPeriodResult?)context.Previous;

        // The pot's cost is what it starts with; every year after the first, the tax amounts follow their indexation.
        var indexFactor = previous is null
            ? 1m
            : taxation.System.AmountsIndexation.Factor(context.PreviousYearInflationRate);
        var position = (previous?.TaxPosition ?? CapitalTaxPosition.Open(context.OpeningBalance))
            .StartYear(context.OpeningBalance, indexFactor);

        var passedIn = context.PassedInAdjustment;
        var accumulating = number <= Options.AccumulationYears;
        var contribution = accumulating ? Contribution(context) : 0m;
        position = position.Adjust(passedIn.AtStart, context.OpeningBalance);
        var balance = context.OpeningBalance + passedIn.AtStart;
        position = position.Adjust(contribution, balance);

        var beforeReturn = context.OpeningBalance + (passedIn.AtStart + contribution);
        var available = beforeReturn + beforeReturn * context.InterestRate;
        var holdings = position.SettleHoldings(rules, calendarYear, available);
        position = holdings.Position;

        // The payout takes at most what the tax leaves. Taking all of it leaves exactly nothing, apart from the
        // adjustments passed in for the end of the year, which don't count.
        var left = available - holdings.Tax;
        var payout = accumulating || left <= 0m ? 0m : Payout(number, balance, context.InterestRate, left);
        var atEnd = payout == left ? -available : -(holdings.Tax + payout);
        position = position.Adjust(passedIn.AtEnd, left);
        position = position.Adjust(-payout, left + passedIn.AtEnd);

        var gains = position.SettleGains(rules, calendarYear);
        return new TaxedYear(contribution, payout, holdings.Tax, gains.Tax, atEnd, calendarYear, gains.Position);
    }

    /// <summary>
    /// The contribution of an accumulation year: the one the calculator works out for the alternative, or the planned one
    /// of the pension pot.
    /// </summary>
    private decimal Contribution(PeriodContext context) =>
        _contributionOf is { } contributionOf ? contributionOf(context.PeriodNumber) : PlannedContribution(context);

    /// <summary>
    /// The contribution of an accumulation year: <see cref="PensionOptions.Contribution"/> in the first, and last year's
    /// in every year after it, raised by the annual increase and by the linked share of the inflation of the year before.
    /// A contribution is always made in full, so last year's is the one in the previous result.
    /// </summary>
    private decimal PlannedContribution(PeriodContext context)
    {
        var previous = (PotPeriodResult?)context.Previous;
        return previous is null
            ? Options.Contribution
            : previous.Contribution.Nominal
                * (1m + Options.AnnualContributionIncrease)
                * (1m + Options.ContributionInflationLinkage * context.PreviousYearInflationRate);
    }

    /// <summary>
    /// The payout of a year after the accumulation years: the annuity of what the pot holds at its start over the payout
    /// years left, but never more than is left at its end, and all of that in the last payout year and after it.
    /// </summary>
    /// <param name="year">The number of the year.</param>
    /// <param name="balance">What the pot holds at the start of the year, with the adjustments passed in for then.</param>
    /// <param name="rate">The return of the year.</param>
    /// <param name="left">What is left to pay out at the end of the year; more than nothing.</param>
    private decimal Payout(int year, decimal balance, decimal rate, decimal left)
    {
        // Counted from the first payout year, so a long accumulation can't overflow it.
        var yearsLeft = Options.PayoutYears - (year - Options.AccumulationYears) + 1;
        return yearsLeft <= 1 ? left : Math.Clamp(Annuity(balance, rate, yearsLeft), 0m, left);
    }

    /// <summary>
    /// The equal payouts that empty a pot in the years left at a constant return: B·r / (1 - (1 + r)^-m), or B / m at
    /// 0 %.
    /// </summary>
    private static decimal Annuity(decimal balance, decimal rate, int years)
    {
        if (rate == 0m)
        {
            return balance / years;
        }

        // Raising whichever of 1 + r and 1 / (1 + r) is below 1 keeps the power at or below 1, so a long payout or an
        // extreme return can't overflow it.
        if (rate > 0m)
        {
            return balance * rate / (1m - Power(1m / (1m + rate), years));
        }

        var growth = Power(1m + rate, years);
        return balance * rate * growth / (growth - 1m);
    }

    /// <summary>Raises a value to a whole power of 0 or more by repeated squaring.</summary>
    private static decimal Power(decimal value, int exponent)
    {
        var result = 1m;
        for (var factor = value; exponent > 0; exponent >>= 1)
        {
            if ((exponent & 1) == 1)
            {
                result *= factor;
            }

            if (exponent > 1)
            {
                factor *= factor;
            }
        }

        return result;
    }

    private static Amount Add(Amount? total, Amount amount) =>
        total is { } sum ? new Amount(sum.Nominal + amount.Nominal, sum.Real + amount.Real) : amount;

    /// <summary>A year of the alternative of a taxed pension.</summary>
    /// <param name="Contribution">The contribution at the start of the year.</param>
    /// <param name="Payout">The payout at the end of the year, before the tax on its gains.</param>
    /// <param name="HoldingsTax">The tax on what the pot holds, paid from the pot.</param>
    /// <param name="GainsTax">The tax on the gains the year realized, paid out of the payout.</param>
    /// <param name="AtEnd">What leaves the pot at the end of the year: the tax on what it holds and the payout.</param>
    /// <param name="CalendarYear">The calendar year.</param>
    /// <param name="Position">What the capital taxes remember after the year.</param>
    private readonly record struct TaxedYear(
        decimal Contribution,
        decimal Payout,
        decimal HoldingsTax,
        decimal GainsTax,
        decimal AtEnd,
        int CalendarYear,
        CapitalTaxPosition Position);
}
