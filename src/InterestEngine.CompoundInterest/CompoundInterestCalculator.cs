using InterestEngine.Core;
using InterestEngine.Tax;

namespace InterestEngine.CompoundInterest;

/// <summary>
/// Calculates compound interest on savings or investments: a starting amount plus a contribution every period, with
/// rates per year. It follows one scenario; use <see cref="ScenarioCompoundInterestCalculator"/> when a rate is a
/// range.
/// </summary>
/// <remarks>
/// <para>
/// Every period the calculator deposits or withdraws a contribution, at the start or the end of the period: in the first
/// year <see cref="CompoundInterestOptions.Contribution"/>, and from the start of every later year last year's
/// contribution times 1 + <see cref="CompoundInterestOptions.AnnualContributionIncrease"/> and times 1 +
/// <see cref="CompoundInterestOptions.ContributionInflationLinkage"/> × the inflation of the year before. That is the
/// inflation the calculation itself had, so every scenario and every random run raises the contribution its own way.
/// </para>
/// <para>
/// A withdrawal never takes more than the balance holds at that moment, counting the adjustments passed in for the
/// period and, at the end of a period, its interest; what it can't take is the period's
/// <see cref="CompoundInterestPeriodResult.Shortfall"/>, and next year's withdrawal is still raised from the planned one.
/// Deposits, and adjustments passed in through <see cref="IInterestSimulation{TResult}.Adjust"/> or a
/// <see cref="PeriodInput"/>, are made in full; the adjustments passed in never follow inflation.
/// </para>
/// <para>
/// Every rate is annual, also in a <see cref="PeriodInput"/>: an <see cref="AnnualRateSelector"/> picks each period's
/// annual value and converts it. The results report the rates per period.
/// </para>
/// <para>
/// With <see cref="CompoundInterestOptions.Taxation"/> the pot pays the capital taxes of its asset class at the end of
/// the last period of every tax year: the taxes on what it holds from the pot, before the withdrawal of that moment, and
/// the taxes on the gains its withdrawals realized out of what was withdrawn. A withdrawal sells its share of the pot at
/// average cost. The results report the tax of the period, the total so far, the tax a full withdrawal would still
/// cost, and the position the next period continues from.
/// </para>
/// </remarks>
public sealed class CompoundInterestCalculator : InterestEngineBase<CompoundInterestPeriodResult>
{
    private const string RangeMessage =
        "A rate is a range. Pass a rate selector to follow one scenario, or use a ScenarioCompoundInterestCalculator "
        + "to calculate all four.";

    private readonly int _periodsPerYear;
    private readonly IReadOnlyList<CapitalTax>? _capitalTaxes;

    /// <summary>Creates the calculator.</summary>
    /// <param name="options">The configuration.</param>
    /// <param name="rateSelector">
    /// Picks each period's annual value from a rate. Leave <see langword="null"/> to accept fixed rates only, or pass a
    /// <see cref="ScenarioRateSelector"/> to follow one scenario through ranges.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The period, the interest rate convention or the contribution timing in <paramref name="options"/> is not a
    /// defined value, its annual contribution increase is -100 % or lower, its contribution inflation linkage is not
    /// between 0 and 1, or the pot is taxed with an asset class that is not a defined value or a taxation with a value
    /// out of range.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// A rate in <paramref name="options"/> is a range and no <paramref name="rateSelector"/> is given, or the pot is
    /// taxed without an asset class or with an invalid taxation (see <see cref="Taxation.Validate"/>).
    /// </exception>
    public CompoundInterestCalculator(CompoundInterestOptions options, IRateSelector? rateSelector = null)
        : base(ToEngineOptions(options, rateSelector), new AnnualRateSelector(rateSelector, options.InterestRateConvention))
    {
        Options = options;

        // The base constructor has rejected an undefined period, and a taxed pot without a defined asset class.
        _periodsPerYear = options.Period.PeriodsPerYear();
        if (options.Taxation is { } taxation)
        {
            _capitalTaxes = taxation.System.CapitalTaxes(options.AssetClass!.Value);
        }
    }

    /// <summary>The configuration.</summary>
    public CompoundInterestOptions Options { get; }

    /// <inheritdoc />
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context)
    {
        if (_capitalTaxes is not null)
        {
            var taxed = Taxed(context, _capitalTaxes);
            return new PeriodAdjustment(
                AtStart: taxed.ContributionAtStart,
                AtEnd: taxed.ContributionAtEnd - taxed.HoldingsTax);
        }

        var contribution = Contribution(context);
        return Options.ContributionTiming == ContributionTiming.Start
            ? new PeriodAdjustment(AtStart: contribution, AtEnd: 0m)
            : new PeriodAdjustment(AtStart: 0m, AtEnd: contribution);
    }

    /// <inheritdoc />
    protected override CompoundInterestPeriodResult CreateResult(
        PeriodResult result,
        PeriodContext context,
        PeriodAdjustment scheduled)
    {
        // A tax paid from the pot is part of what was scheduled at the end, so a taxed pot works its contribution out
        // again.
        TaxedPeriod? taxed = _capitalTaxes is null ? null : Taxed(context, _capitalTaxes);
        var made = taxed is { } period
            ? period.ContributionAtStart + period.ContributionAtEnd
            : scheduled.AtStart + scheduled.AtEnd;
        var planned = PlannedContribution(context);
        var shortfall = made - planned;

        // Deflated by the price index at the moment the contribution is due, like the adjustments.
        var priceIndex = Options.ContributionTiming == ContributionTiming.Start
            ? context.Previous?.PriceIndex ?? 1m
            : result.PriceIndex;

        var figures = new CompoundInterestPeriodResult(result)
        {
            Contribution = new Amount(made, made / priceIndex),
            Shortfall = new Amount(shortfall, shortfall / priceIndex),
            PlannedContribution = new Amount(planned, planned / priceIndex),
        };
        if (taxed is not { } taxedPeriod)
        {
            return figures;
        }

        // The taxes are paid, and the tax still due on the gains is worked out, at the end of the period.
        var tax = taxedPeriod.HoldingsTax + taxedPeriod.GainsTax;
        var taxPaid = new Amount(tax, tax / result.PriceIndex);
        var deferred = taxedPeriod.Position.DeferredTax(_capitalTaxes!, taxedPeriod.Year, result.ClosingBalance.Nominal);
        return figures with
        {
            Tax = taxPaid,
            TotalTax = ((CompoundInterestPeriodResult?)context.Previous)?.TotalTax is { } total
                ? new Amount(total.Nominal + taxPaid.Nominal, total.Real + taxPaid.Real)
                : taxPaid,
            DeferredTax = new Amount(deferred, deferred / result.PriceIndex),
            TaxPosition = taxedPeriod.Position,
        };
    }

    /// <summary>Checks the options and turns them into the options of the engine underneath.</summary>
    private static InterestEngineOptions ToEngineOptions(CompoundInterestOptions options, IRateSelector? rateSelector)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.ContributionTiming))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ContributionTiming,
                "The contribution timing is not a defined value.");
        }

        if (options.AnnualContributionIncrease <= -1m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.AnnualContributionIncrease,
                "The annual contribution increase is -100 % or lower.");
        }

        if (options.ContributionInflationLinkage is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ContributionInflationLinkage,
                "The contribution inflation linkage is not between 0 and 1.");
        }

        if (options.Taxation is { } taxation)
        {
            if (options.AssetClass is not { } assetClass)
            {
                throw new ArgumentException("The pot is taxed, but its asset class is not set.", nameof(options));
            }

            if (!Enum.IsDefined(assetClass))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options),
                    assetClass,
                    "The asset class is not a defined value.");
            }

            taxation.Validate(nameof(options));
        }

        // The engine underneath always gets an AnnualRateSelector, so it can't tell that no rate selector was given.
        if (rateSelector is null && (options.AnnualInterestRate.IsRange || options.AnnualInflationRate is { IsRange: true }))
        {
            throw new ArgumentException(RangeMessage, nameof(options));
        }

        // The rates stay annual: the AnnualRateSelector converts each period's value.
        return new InterestEngineOptions
        {
            Period = options.Period,
            InterestRate = options.AnnualInterestRate,
            InflationRate = options.AnnualInflationRate,
            Currency = options.Currency,
        };
    }

    /// <summary>
    /// The contribution the plan makes in a period: the planned one, except that a withdrawal stops at what the
    /// balance holds when it is due.
    /// </summary>
    private decimal Contribution(PeriodContext context)
    {
        // The balance when the withdrawal is due, worked out the way the engine will calculate the period.
        var passedIn = context.PassedInAdjustment;
        var available = context.OpeningBalance + passedIn.AtStart;
        if (Options.ContributionTiming == ContributionTiming.End)
        {
            available = available + available * context.InterestRate + passedIn.AtEnd;
        }

        return Made(PlannedContribution(context), available);
    }

    /// <summary>
    /// What happens to a taxed pot in a period: the contribution the plan makes, the taxes settled at the end of a tax
    /// year, and the position the next period continues from. It follows the period the way the engine will calculate
    /// it: at the start the adjustments passed in and then the plan's contribution, then the interest, and at the end the
    /// taxes on what the pot holds, the adjustments passed in, the plan's contribution and the taxes on realized gains.
    /// </summary>
    private TaxedPeriod Taxed(PeriodContext context, IReadOnlyList<CapitalTax> rules)
    {
        var taxation = Options.Taxation!;
        var year = taxation.CalendarYear(Options.Period.YearOf(context.PeriodNumber));
        var previous = (CompoundInterestPeriodResult?)context.Previous;

        // The pot's cost is what it starts with; every year after the first, the tax amounts follow their indexation.
        var position = previous?.TaxPosition ?? CapitalTaxPosition.Open(context.OpeningBalance);
        if (Options.Period.IsFirstPeriodOfYear(context.PeriodNumber))
        {
            var indexFactor = previous is null
                ? 1m
                : taxation.System.AmountsIndexation.Factor(context.PreviousYearInflationRate);
            position = position.StartYear(context.OpeningBalance, indexFactor);
        }

        var planned = PlannedContribution(context);
        var passedIn = context.PassedInAdjustment;
        var atStart = Options.ContributionTiming == ContributionTiming.Start;

        var balance = context.OpeningBalance;
        position = position.Adjust(passedIn.AtStart, balance);
        balance += passedIn.AtStart;
        var contributionAtStart = atStart ? Made(planned, balance) : 0m;
        position = position.Adjust(contributionAtStart, balance);

        var balanceBeforeInterest = context.OpeningBalance + (passedIn.AtStart + contributionAtStart);
        balance = balanceBeforeInterest + balanceBeforeInterest * context.InterestRate;

        var endOfYear = Options.Period.IsLastPeriodOfYear(context.PeriodNumber);
        var holdingsTax = 0m;
        if (endOfYear)
        {
            var settlement = position.SettleHoldings(rules, year, balance);
            holdingsTax = settlement.Tax;
            position = settlement.Position;
            balance -= holdingsTax;
        }

        position = position.Adjust(passedIn.AtEnd, balance);
        balance += passedIn.AtEnd;
        var contributionAtEnd = atStart ? 0m : Made(planned, balance);
        position = position.Adjust(contributionAtEnd, balance);

        var gainsTax = 0m;
        if (endOfYear)
        {
            var settlement = position.SettleGains(rules, year);
            gainsTax = settlement.Tax;
            position = settlement.Position;
        }

        return new TaxedPeriod(contributionAtStart, contributionAtEnd, holdingsTax, gainsTax, year, position);
    }

    /// <summary>
    /// The contribution the plan can make: the planned one, except that a withdrawal stops at what is available.
    /// </summary>
    private static decimal Made(decimal planned, decimal available) =>
        planned >= 0m ? planned : available > 0m ? Math.Max(planned, -available) : 0m;

    /// <summary>
    /// The contribution the plan intends for a period: <see cref="CompoundInterestOptions.Contribution"/> in the first
    /// year, and the previous period's planned contribution after that, raised at the start of every year by the annual
    /// increase and by the linked share of the inflation of the year before. It depends on the inflation the calculation
    /// had, so it is carried from period to period rather than worked out from the period number.
    /// </summary>
    private decimal PlannedContribution(PeriodContext context)
    {
        var previous = (CompoundInterestPeriodResult?)context.Previous;
        if (previous is null)
        {
            return Options.Contribution;
        }

        var planned = previous.PlannedContribution.Nominal;
        if ((context.PeriodNumber - 1) % _periodsPerYear != 0)
        {
            return planned;
        }

        return planned
            * (1m + Options.AnnualContributionIncrease)
            * (1m + Options.ContributionInflationLinkage * context.PreviousYearInflationRate);
    }

    /// <summary>What happens to a taxed pot in a period.</summary>
    /// <param name="ContributionAtStart">The contribution the plan makes at the start of the period.</param>
    /// <param name="ContributionAtEnd">The contribution the plan makes at the end of the period.</param>
    /// <param name="HoldingsTax">The tax on what the pot holds, paid from the pot at the end of a tax year.</param>
    /// <param name="GainsTax">The tax on realized gains, paid out of the withdrawals at the end of a tax year.</param>
    /// <param name="Year">The calendar year of the period.</param>
    /// <param name="Position">The position after the period.</param>
    private readonly record struct TaxedPeriod(
        decimal ContributionAtStart,
        decimal ContributionAtEnd,
        decimal HoldingsTax,
        decimal GainsTax,
        int Year,
        CapitalTaxPosition Position);
}
