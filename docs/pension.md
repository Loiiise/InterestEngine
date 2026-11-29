# InterestEngine.Pension

What saving for a private pension (*lijfrente*) yields, year by year, next to investing the same money elsewhere:
- contributions during the accumulation years;
- payouts during the payout years;
- optionally the Dutch tax treatment that sets the two apart.

It is always yearly. The plan uses it for every pension.

## Types

| Type | What it is |
|---|---|
| `PensionOptions` | The configuration: return, inflation, years, contribution, taxation. |
| `PensionCalculator` | The engine for one scenario, built from two internal `PotCalculator`s: the pension pot and the *alternative*. |
| `ScenarioPensionCalculator` | The four scenarios and the random runs. |
| `PensionPeriodResult` | One year of the pension pot, with the alternative's year in `Alternative` and the tax figures. |
| `PotPeriodResult` | One year of one route. |

## Options

| Option | Meaning |
|---|---|
| `AnnualInterestRate` | The return per year on both routes, fixed or a range. |
| `AnnualInflationRate` | Per year; `null` is 0 %. |
| `AccumulationYears` | Years of saving (*opbouwfase*), each starting with a contribution; 0 starts the payouts at once. At least 0. |
| `PayoutYears` | Years of payouts (*uitkeringsduur*) after the accumulation; the last pays out everything left. At least 1. |
| `Contribution` | The gross contribution (*inleg*) at the start of year 1; never negative. |
| `AnnualContributionIncrease`, `ContributionInflationLinkage` | How later contributions grow, as for a pot: an `Indexation` underneath. |
| `Taxation` | The owner's taxes; `null` leaves both routes untaxed, so they come out the same. |
| `AlternativeAssetClass` | What the alternative holds for box 3: `Investments` unless set. |
| `Currency` | The currency of every amount, which every result carries; `EUR` unless set. Both routes calculate in it. |

The **starting amount** is capital both routes start with.

## How a year goes

- **Two routes, one market.** The same money takes two routes:
  - the pension pot;
  - the alternative, invested outside a pension.

  Every year the calculator picks the return and the inflation once, for both, so they see the same market in every
  scenario and run.
- **Contributions** come at the start of every accumulation year: `Contribution` in year 1, then raised each year by
  the increase and the linked share of last year's inflation.
- **Payouts** come at the end of every payout year:
  - each is the annuity of what the pot holds over the payout years left, recalculated every year, so it stays level
    while the return does;
  - the last payout year pays out everything left, and any later year pays out whatever remains;
  - a payout is never negative.
- **Adjustments passed in** go to both routes in full. The payouts after them are recalculated; an adjustment at the
  end of a year counts from the next year.
- **Rates are annual**, in the options, inputs and results alike, because every period is a year.

### Contributions from outside

`StartSimulation(startingAmount, Func<int, decimal> contributions)` lets the caller decide each accumulation year's
contribution, as the plan does:

- The callback is asked once per accumulation year, by year number, before anything else, and never in payout years.
- A negative value makes `Next` throw and leaves the simulation as it was.
- The options' planned contributions are ignored, and a contribution from outside is taxed like a planned one.

## Taxes

Without a `Taxation` both routes are equal. With one, the Dutch treatment applies:

- **Contributions are deductible** from the income, up to `TaxSystem.PensionDeductionLimit` (the *jaarruimte*), and
  what that saves is refunded (`TaxRefund`).
- **The pension pot pays no capital tax.**
- **Payouts are taxed as income** on top of the own income of their year. The part that pays back contributions that
  were *not* deducted comes back tax-free first (*saldomethode*); the starting amount counts as deducted.
- **The alternative** is invested from net income, so it takes the contribution minus the refund (`NetContribution`),
  and pays the capital taxes of `AlternativeAssetClass`.
- **Both routes cost the same.** `Advantage` = the pension's total net payouts − the alternative's: what the tax
  treatment is worth.
- **Calendar years decide the rules.** The income tax of a year follows the rules and incomes of its calendar year
  (including the state pension age), not the pension date.

Left out:
- adjustments passed in are neither deducted nor taxed in the pension;
- early withdrawal isn't taxed as cashing in;
- the yearly cap on contributions that come back tax-free (€2,269 in 2026) isn't applied;
- a contribution deducted in a year without an income tax still counts as deducted.

## Results

`PensionPeriodResult` holds the pension pot's figures:
- the balances are what the pot holds;
- `Interest` is its return;
- `Adjustment` is contribution − payout + adjustments passed in.

| Property | Meaning |
|---|---|
| `Contribution`, `Payout` | This year's; the payout is positive, and 0 during accumulation. |
| `TotalContributions`, `TotalPayouts` | Running sums. |
| `Alternative` | The alternative's `PotPeriodResult`, with its `Tax`, `DeferredTax` and `TaxPosition`. |
| `DeductedContribution`, `TaxRefund`, `NetContribution` | The tax figures of the contribution. |
| `PayoutTax`, `NetPayout` | The tax figures of the payout. |
| `TotalTaxRefunds`, `TotalPayoutTax`, `TotalNetPayouts`, `Advantage` | Running sums and the comparison. |

Contributions are deflated at the start of the year; payouts and taxes at its end.

In a summary of several years (`Summarize`, see [core.md](core.md)), the contributions, payouts and their tax figures
are summed, the running totals and `Advantage` are the last year's, the `Alternative` is summarized the same way, and
the return is compounded over the years.

## Example

```csharp
var options = new PensionOptions
{
    AnnualInterestRate = Rate.Range(0.02m, 0.08m),
    AnnualInflationRate = Rate.Fixed(0.02m),
    AccumulationYears = 25,
    PayoutYears = 20,
    Contribution = 5_000m,
    ContributionInflationLinkage = 1m,
    Taxation = new Taxation { System = TaxSystemPresets.For(Country.Netherlands, 2026), StartYear = 2026, Income = [new Income { Amount = 60_000m }] },
};

var years = new ScenarioPensionCalculator(options).CalculatePeriods(startingAmount: 0m, periods: 45);
var advantageAtTheEnd = years[^1].RandomRuns.Distribution(r => r.Advantage.Real).Median;
```

## Where to look in the code

| Location | What's there |
|---|---|
| `PensionCalculator.cs` | The yearly loop over both routes, and the tax step. |
| `PotCalculator.cs` | One route's contributions, payouts (an annuity from Core's `Annuity.Payment`, as the loan uses) and the alternative's capital taxes. |
| `PensionTax.cs` | The deduction and payout tax; internal, built on `TaxYear`. |
| `PensionPeriodResult.cs`, `PotPeriodResult.cs` | The results, and how their figures combine in a summary. |
| `tests/InterestEngine.Pension.Tests` | Includes an oracle in `TestSupport`. |
