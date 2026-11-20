using InterestEngine.Core;

namespace InterestEngine.Pension;

/// <summary>
/// The engine of one route of a pension calculation, the pension pot or the alternative: what the pot holds, its
/// return, a contribution at the start of every accumulation year and a payout at the end of every payout year.
/// </summary>
/// <remarks>
/// The <see cref="PensionCalculator"/> passes in every year's return and inflation, as fixed rates in a
/// <see cref="PeriodInput"/>, so both routes share the rates the calculator picked once. The engine keeps no state of a
/// calculation, so one engine runs the simulations of both routes.
/// </remarks>
internal sealed class PotCalculator : InterestEngineBase<PotPeriodResult>
{
    public PotCalculator(PensionOptions options)
        : base(new InterestEngineOptions { Period = Period.Year, InterestRate = default })
    {
        Options = options;
    }

    /// <summary>The plan of contributions and payouts, as the calculator checked it.</summary>
    public PensionOptions Options { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context)
    {
        var year = context.PeriodNumber;
        if (year <= Options.AccumulationYears)
        {
            return new PeriodAdjustment(AtStart: PlannedContribution(context), AtEnd: 0m);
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

        // Counted from the first payout year, so a long accumulation can't overflow it.
        var yearsLeft = Options.PayoutYears - (year - Options.AccumulationYears) + 1;
        var payout = yearsLeft <= 1
            ? available
            : Math.Clamp(Annuity(balance, context.InterestRate, yearsLeft), 0m, available);
        return new PeriodAdjustment(AtStart: 0m, AtEnd: -payout);
    }

    /// <inheritdoc />
    protected override PotPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled)
    {
        // The contribution is made at the start of the year and the payout at its end, so each is deflated by the price
        // index of its moment, like the adjustments.
        var contribution = scheduled.AtStart;
        var payout = -scheduled.AtEnd;
        var contributed = new Amount(contribution, contribution / (context.Previous?.PriceIndex ?? 1m));
        var paidOut = new Amount(payout, payout / result.PriceIndex);

        var previous = (PotPeriodResult?)context.Previous;
        return new PotPeriodResult(result)
        {
            Contribution = contributed,
            Payout = paidOut,
            TotalContributions = Add(previous?.TotalContributions, contributed),
            TotalPayouts = Add(previous?.TotalPayouts, paidOut),
        };
    }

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
}
