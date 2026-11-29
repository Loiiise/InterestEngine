# InterestEngine.CompoundInterest

A pot of savings or investments: a starting balance, a contribution or withdrawal every period that can grow every
year, compound interest at an annual rate, and optionally the Dutch taxes on capital (box 3). It runs monthly or
yearly. The plan uses it for every pot and for cash.

## Types

| Type | What it is |
|---|---|
| `CompoundInterestOptions` | The configuration (below). |
| `CompoundInterestCalculator` | The engine for one scenario; derives from `InterestEngineBase<CompoundInterestPeriodResult>`. |
| `ScenarioCompoundInterestCalculator` | The four scenarios and the random runs. |
| `CompoundInterestPeriodResult` | The outcome of one period. |
| `ContributionTiming` | `Start` (annuity due, the default) or `End` (ordinary annuity). |

## Options

| Option | Meaning |
|---|---|
| `Period` | `Month` or `Year`. With an effective rate both grow alike per year; monthly shows every month and takes monthly contributions. |
| `AnnualInterestRate` | The interest or return per year, fixed or a range. |
| `InterestRateConvention` | `Effective` (the default) or `Nominal`. |
| `AnnualInflationRate` | Per year, effective; `null` is 0 %. |
| `Contribution` | Deposited (positive) or withdrawn (negative) every period of the first year. |
| `ContributionTiming` | When in the period it is made. |
| `AnnualContributionIncrease` | Yearly growth of the contribution, compounding (above −100 %). |
| `ContributionInflationLinkage` | 0 to 1: the share of last year's inflation the contribution follows. |
| `Taxation` | A `Taxation` to pay box 3; `null` leaves the pot untaxed. |
| `AssetClass` | `Savings`, `Investments` or `RealEstate`: which capital taxes of the system apply. Required when taxed, ignored otherwise. |
| `Currency` | The currency of every amount, which every result carries; `EUR` unless set. |

## How a period goes

- **The contribution.** The first year contributes `Contribution` every period. At the start of every later year the
  planned contribution is multiplied by (1 + increase) × (1 + linkage × the inflation of the year before), using the
  calculation's own inflation, so every scenario and run raises it differently. A withdrawal follows the same rule.
  The two options are an `Indexation` (Core) underneath, the same rule incomes, home values and tax amounts follow.
- **A withdrawal never overdraws.** It takes at most what the balance holds when it is due, counting the adjustments
  passed in and, at the end of a period, that period's interest.
  - What it can't take is the period's `Shortfall`.
  - Next year's withdrawal is still raised from the *planned* one (`PlannedContribution`), not from what was made.
- **Adjustments passed in** (`Adjust`, `PeriodInput`) are made in full and never follow inflation.
- **Rates are annual everywhere**, also in a `PeriodInput`. An `AnnualRateSelector` picks the annual value and
  converts it; the results report rates per period.

## Taxes (box 3)

With a `Taxation`, the pot pays the capital taxes of its `AssetClass` from `Taxation.System`, at the end of the last
period of every tax year. The tax years are the years of the calculation, named by `Taxation.StartYear`.

- **Taxes on what the pot holds** (wealth, a deemed return, the actual return) are paid *from the pot*, before the
  withdrawal of that moment, which then takes at most what is left.
- **Taxes on realized gains** are paid *out of the year's withdrawals*: the pot itself is untouched, and the tax comes
  off what was withdrawn.
- **A withdrawal sells its share of the pot at average cost.** That share of the cost basis goes with it, and the rest
  is a realized gain or loss.
- **The pot's allowance and losses are its own.** Pots calculated on their own don't share them, and debts don't lower
  the tax. In a plan the household's pots are taxed together instead, with one allowance and minus its debts (see
  [plan.md](plan.md)); there a pot's engine only pays the taxes on realized gains.

The state the taxes need (cost basis, losses carried forward, the figures of the year) is a `CapitalTaxPosition`,
carried from period to period in each result's `TaxPosition`. See [tax.md](tax.md) for the bases and rules.

## Results

`CompoundInterestPeriodResult` adds to `PeriodResult`:

| Property | Meaning |
|---|---|
| `Contribution` | What the plan deposited or withdrew this period; part of `Adjustment`. |
| `Shortfall` | The part of a planned withdrawal that couldn't be made; 0 for a deposit. |
| `PlannedContribution` | What was intended: `Contribution` minus `Shortfall`. Next year's raise starts from it. |
| `Tax` | The capital tax settled this period, in the last period of a tax year: the taxes on holdings *plus* those on realized gains. |
| `TotalTax` | Running sum of `Tax`. |
| `DeferredTax` | The tax still to pay on gains if the whole pot were withdrawn now (*latente belastingclaim*). |
| `TaxPosition` | The `CapitalTaxPosition` after the period; `null` when untaxed. |

The contribution figures are deflated at the moment the contribution is due: the start or the end of the period.

In a summary of several periods (`Summarize`, see [core.md](core.md)), `Contribution`, `Shortfall`,
`PlannedContribution` and `Tax` are summed, and `TotalTax`, `DeferredTax` and `TaxPosition` are the last period's. Twelve
monthly results summarize to the year: at 5 % a year the summary's `InterestRate` is 5 %, and without contributions it
equals the result of a yearly pot.

## Example

```csharp
var options = new CompoundInterestOptions
{
    Period = Period.Year,
    AnnualInterestRate = Rate.Fixed(0.06m),
    Contribution = 3_000m,
    AnnualContributionIncrease = 0.02m,
    Taxation = new Taxation { System = TaxSystemPresets.For(Country.Netherlands, 2026), StartYear = 2026 },
    AssetClass = AssetClass.Investments,
};

var years = new CompoundInterestCalculator(options).CalculatePeriods(startingAmount: 50_000m, periods: 20);
var taxPaid = years[^1].TotalTax.Nominal;
```

## Where to look in the code

| Location | What's there |
|---|---|
| `CompoundInterestCalculator.cs` | Everything, in its private `Taxed` method: how a taxed period unfolds, step by step (adjustments passed in, contribution, interest, holdings tax, end adjustments, gains tax). |
| `CompoundInterestPeriodResult.cs` | The result, and how its figures combine in a summary. |
| `tests/InterestEngine.CompoundInterest.Tests` | Holdings taxes, realized-gain taxes, withdrawals, linkage, and an oracle in `TestSupport`. |
