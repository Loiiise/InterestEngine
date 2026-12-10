# InterestEngine.Core

The foundation every engine builds on: what an engine is, how rates and periods work, how scenarios and random runs are
calculated, and a base class for one-balance engines. It has no dependencies and knows nothing about money products or
taxes. Read [architecture.md](architecture.md) for how the pieces fit together; this page is the tour of the types.

## Engines and simulations

| Type | What it is |
|---|---|
| `IInterestEngine<TResult>` | An engine: `Period`, `CalculateFinal`, `CalculatePeriods` (by a number of periods or one `PeriodInput` per period), `StartSimulation`. |
| `IInterestSimulation<TResult>` | One step-by-step calculation: `Next(PeriodInput?)`, `Adjust(decimal)`, `Results`, `PeriodsCompleted`. Not thread-safe. |
| `SimulationExtensions.Run` | Runs a simulation for *n* periods or over a list of inputs; the batch methods of every engine use it. |
| `PeriodInput` | Changes for one period: `InterestRate` and `InflationRate` overrides (each a `Rate?`), `AdjustmentAtStart`, `AdjustmentAtEnd`. |
| `InterestEngineBase<TResult>` | Base class for one-balance engines: picks rates, schedules adjustments, calculates the period, deflates. See below. |
| `StandardInterestEngine` | The plain engine on `InterestEngineOptions` (`Period`, `InterestRate` and `InflationRate`, both per period, and `Currency`): it schedules nothing and returns `PeriodResult`. |
| `ScenarioInterestEngine<TResult>` | Runs an engine for all four scenarios and every random run. See below. |
| `ScenarioInterestEngine` | The scenario engine for `StandardInterestEngine`. |

`Adjust(amount)` deposits (positive) or withdraws (negative) at the start of the next period and adds up over several
calls; in a scenario simulation it applies to every scenario and every run.

## Results

`PeriodResult` is the outcome of one period in one scenario, or a summary of several consecutive periods (see
Summaries below). It is a record with value equality, and every engine's result derives from it.

| Property | Meaning |
|---|---|
| `PeriodNumber` | From 1; for a summary, the last period it covers. |
| `PeriodCount`, `FirstPeriodNumber` | How many periods the result covers (1 for every engine's result) and the first of them. |
| `Currency` | The currency of every amount in the result: that of the engine that calculated it. Required. |
| `InterestRate`, `InflationRate` | The rates *per period* that were applied; for a summary, compounded over its periods. |
| `RealInterestRate` | (1 + interest) / (1 + inflation) − 1 (Fisher). |
| `PriceIndex` | Product of (1 + inflation) up to the end of this period; 1 at the start of the calculation. |
| `OpeningBalance`, `Adjustment`, `Interest`, `ClosingBalance` | Opening + adjustment + interest = closing, nominal. |
| `TotalAdjustments`, `TotalInterest` | Running sums up to and including this period. |

`Amount(Nominal, Real)` is a money figure in money of the moment, and divided by the price index of that moment. Money
moved at the start of a period is deflated by the index at the start; interest, money at the end and balances by the
index at the end. So real values don't add up exactly. Amounts add and subtract (`+`, `−`) nominal to nominal and real
to real, the way running totals add up. `Amount.Deflate(nominal, priceIndex)` makes one from money of a moment, so an
engine never has to divide by the price index itself; every engine uses these rather than helpers of its own.

## Summaries

`results.Summarize()` (`PeriodResultExtensions`) turns the results of consecutive periods into one result of the same
type that covers them all, as if they were one longer period. It works for every engine.

| Figure | In a summary |
|---|---|
| `OpeningBalance` | The first period's. |
| `Adjustment`, `Interest`, and every other amount that moves in a period (contributions, payments, taxes, incomes …) | Summed, nominal and real alike. |
| `ClosingBalance`, `PriceIndex`, the running totals, and every other figure of a moment (a home value, a deferred tax …) | The last period's. |
| `InterestRate`, `InflationRate` | Compounded, Π(1 + rate) − 1: the rate over the whole span, not per year. A year of months at 5 % a year gives 5 %; thirty years give about 332 %. |
| `RealInterestRate` | Worked out from the compounded rates by Fisher. |
| `PeriodNumber`, `PeriodCount`, `FirstPeriodNumber` | The last period, the number of periods, the first. |
| `Currency` | The first period's. |

- Opening + adjustment + interest = closing still holds, and in a summary from period 1 on every summed figure equals
  the last period's running total.
- The interest rate is *time-weighted*: what one unit that stayed in all along grew by, whenever money came in or went
  out. It isn't the return on the money put in (a money-weighted return).
- The results may be summaries themselves, so summarizing the years gives the same as summarizing the months.
  `months.Chunk(12).Select(year => year.Summarize())` gives the years. A single result is its own summary.
- `Summarize` throws `ArgumentException` for no results, a null, results of different types, or periods that don't
  follow on (the random runs of one period, for example), and `NotSupportedException` for a derived result that doesn't
  combine its own figures.
- On a list of `ScenarioResult<TResult>`, `Summarize()` summarizes every scenario and every random run along its own
  path. A distribution over the summary's runs is one over whole runs, which the distributions of separate periods
  can't give:
  `whole.RandomRuns.Distribution(r => r.Interest.Real).Median` is the median interest of a whole run.
- A summary is a report, not meant to be handed back to an engine.

Each result record says how its own figures combine, because a name can't tell a flow from a figure of a moment. It
overrides the protected `Combine(next)`, starting from the base figures:

```csharp
protected override MyResult Combine(PeriodResult next)
{
    var later = (MyResult)next;
    return new MyResult(base.Combine(next)) { Fee = Fee + later.Fee, Level = later.Level };
}
```

Left out: annualized rates ("x % a year") and a money-weighted return.

## Periods and rates

- **`Period`**: `Year` or `Month`. `PeriodExtensions` gives:
  - `PeriodsPerYear()`, which is 1 or 12;
  - `YearOf(periodNumber)`, the calculation year, from 1, counted from the first period;
  - `IsFirstPeriodOfYear(n)` and `IsLastPeriodOfYear(n)`.
- **`Rate`**: a fraction, fixed or a range.
  - `Rate.Fixed(r)` and `Rate.Range(min, max)`;
  - `IsRange`, `Minimum`, `Maximum`;
  - every rate must be above −100 %, and `default(Rate)` is fixed 0 %.
- **`AnnualRateConvention`**: how an annual rate becomes a rate per period.
  - `Effective`: twelve months compound to exactly the annual rate. A month gets (1 + annual)^(1/12) − 1, worked out
    in decimal by Newton's method.
  - `Nominal`: annual / 12, the way mortgage interest is charged.
- **`AnnualRates.ToPeriodRate(annual, period, convention)`**: the conversion itself.

## Rate selection and scenarios

| Type | What it does |
|---|---|
| `IRateSelector` | `StartPath(period)` starts one `IRatePath` per simulation. |
| `IRatePath` | `Next(interestRate, inflationRate)` picks the `PeriodRates` of the next period; called once per period. A path that rejects a rate throws `ArgumentException` and stays as it was. |
| `FixedRateSelector.Instance` | Accepts fixed rates only and throws for a range. It is what every engine uses when no selector is given, and what an engine built from engines gives the engines inside it. One instance serves every calculation, as fixed rates carry nothing over. |
| `ScenarioRateSelector(scenario, randomSource?, movement?)` | Picks the way one `Scenario` does. A fixed rate is returned as it is. Every path of `Random` draws from a source split off the selector's random source, so separate calculations never share their numbers. |
| `AnnualRateSelector(rateSelector?, interestRateConvention)` | Picks the *annual* value with another selector, then converts it: interest by the convention, inflation always effective. Every public engine with annual options uses one inside. |
| `Scenario` | `Minimum` (lowest interest with highest inflation), `Maximum` (the reverse), `Average` (midpoints), `Random`. |
| `RateMovement` | How the random rates move. See below. |
| `RandomScenarioOptions` | `Runs` (1,000 by default) and `Movement` (`RateMovement.Default`). |
| `IRandomSource`, `SystemRandomSource(seed?)` | Random fractions in [0, 1). A seed makes the runs reproducible. `Split()` gives a source of its own for one calculation; `SystemRandomSource` seeds it with its next number, so the splits of a seed always come in the same order. |

**`RateMovement`** sets how the rates of `Random` move:

- `RateMovement.Independent`: fresh uniform values every period, which carry nothing over.
- `RateMovement.Default`: correlation 0.2 and persistence 0.6, as interest rates moved with inflation in the euro
  countries from 2003: interest follows inflation a little, and both keep part of where they were for a year or two.
  The values are the rate history's estimate pooled over every country, rounded to 0.05 (see [rates.md](rates.md)), and
  a test in the Data project checks that they still match it. Core doesn't read the history itself, so it keeps the
  rounded values as constants.
  - **Correlation** (−1 to 1): how strongly interest follows inflation.
  - **Persistence** (0 to 1, per year): how much of a rate's distance from the middle of its range is left a year
    later. At the default 0.6 a distance halves in about 16 months, at 0.8 in about 3 years. It is per year, so monthly
    and yearly engines behave alike.

  The moving path keeps a hidden standard-normal position per rate and places the rate in its range by the normal
  CDF, so every period's value is still uniform over the range. Whatever the movement, a range means the same; only
  how values depend on each other and on earlier periods changes.

About the scenarios:

- `Minimum` and `Maximum` are about rates, not outcomes: they take the least and the most favourable rate in *every*
  period, so they usually lie far outside the random runs.
- With contributions linked to inflation the nominal order can flip, because `Minimum` raises contributions the most;
  the real order always holds.

## Scenario engines, random runs and statistics

`ScenarioInterestEngine<TResult>(createEngine, randomSource?, randomOptions?)`:

- calls `createEngine(selector)` once per scenario, each time with that scenario's `ScenarioRateSelector`;
- runs `Minimum`, `Maximum` and `Average` once, and the random engine once per run, all in lock-step;
- passes every `Adjust` and `PeriodInput` to all of them;
- gives every random run a source of its own, split off the random source in run order. A run therefore doesn't depend
  on the others: a seeded source reproduces the results, and more runs keep the earlier ones. Each calculation starts
  new runs, so calculating twice with the same engine gives other runs.

`CalculateRandomRuns(startingAmount, periods)` gives the same random runs one at a time, as the sequence is enumerated,
and keeps only the run it is calculating. That's the way to calculate many runs: `CalculatePeriods` keeps every result
of every period of every run (1,000 runs of 360 months is about 100 MB of plain `PeriodResult`s). It doesn't calculate
`Minimum`, `Maximum` and `Average`; each of those is one calculation of the engine with its own `ScenarioRateSelector`.

Each period gives a `ScenarioResult<TResult>`:

| Member | Meaning |
|---|---|
| `Minimum`, `Maximum`, `Average` | The results of those scenarios. |
| `RandomRuns` | A `RandomRuns<TResult>`: the result of every run, in order, with value equality. |
| `Random` | Run 0, one path to illustrate; not a statistic. |
| indexer `[Scenario]` | Gives the result of a scenario; `Random` gives run 0. |

`RandomRuns<TResult>.Distribution(r => figure)` gives a `Distribution` over the runs:

- `Values` (sorted), `Count`, `Lowest`, `Highest`, `Mean`, `Median`;
- `Percentile(p)`, interpolated linearly as Excel's `PERCENTILE.INC` does.

The Runner shows these as bands, the middle share of the runs, each with enough runs beyond its edges (see
[runner.md](runner.md#bands)).

## Building an engine on `InterestEngineBase<TResult>`

```csharp
public sealed class MyEngine(InterestEngineOptions options, IRateSelector? selector = null)
    : InterestEngineBase<MyResult>(options, selector)
{
    protected override PeriodAdjustment GetScheduledAdjustment(PeriodContext context) =>
        new(AtStart: 100m, AtEnd: 0m);   // e.g. deposit 100 at the start of every period

    protected override MyResult CreateResult(PeriodResult result, PeriodContext context, PeriodAdjustment scheduled) =>
        new MyResult(result) { /* figures of your own */ };
}
```

- The constructor rejects a range when no selector is given (`FixedRateSelector.RangeMessage`).
- `GetScheduledAdjustment` is called once per period, after the rates are picked and before anything is calculated.
  Its `PeriodContext` gives:
  - `PeriodNumber` and `OpeningBalance`;
  - the period's `InterestRate` and `InflationRate`;
  - `PreviousYearInflationRate`, the same for every period of a year and 0 in the first year;
  - `PassedInAdjustment`: the `Adjust` calls plus the `PeriodInput` adjustments;
  - `Previous`, the previous result.
- `CreateResult` receives the calculated `PeriodResult`, the same context, and what was scheduled.
- State that must survive to the next period belongs in your result, readable through `context.Previous`.
- The result's `Currency` comes from the options' `Currency`. An engine that builds a `PeriodResult` itself sets it,
  as it is required.
- Override `Combine` in your result too, so its results can be summarized (see Summaries).

## Helpers

| Type | What it does |
|---|---|
| `Currency` | The currency an engine calculates in; only `EUR` so far. Every engine's options have a `Currency` (`EUR` unless set) and every result carries it. Converting and comparing currencies, and checking that a currency is a defined value, are left out. |
| `Indexation` | How an amount changes yearly: `Factor(previousYearInflation)` = (1 + `AnnualIncrease`) × (1 + `InflationLinkage` × inflation). `None` (the default) and `Inflation` are ready-made. Used for contributions, incomes, home values, tax amounts and every amount of a plan. |
| `DecimalPower.Of(value, exponent)`, `DecimalPower.Root(value, degree)` | A whole power and a root in decimal, so compounding keeps decimal's precision where `Math.Pow` would round to 15 digits. `AnnualRates` takes the twelfth root of an annual rate with it, the annuity raises 1 + the rate to the term, and a plan finds the yearly growth that reaches an item's real target. |
| `Annuity.Payment(balance, rate, periods)` | The level payment at the end of every period that pays off a balance in a number of periods at a rate per period. It can't overflow for long terms or extreme rates, and at 0 %, or a rate too small to matter, it splits the balance evenly. The loan (so every mortgage part too) and the pension pot use it. |
| `StandardNormal.Cdf(z)`, `StandardNormal.InverseCdf(p)` | The standard normal distribution in double precision, as the moving paths use it to place a position in a range. Public so the rate history's movement estimate turns rates back into positions the same way (see [rates.md](rates.md)). |
| `PeriodResultExtensions.Summarize(results)` | One result for the results of consecutive periods, or one scenario result for consecutive scenario results; see Summaries. |
| `PeriodResultExtensions.PreviousYearInflationRate(results, period)` | The inflation over the year before the next period, from a list of results: the index at the start of this year divided by the index at the start of the previous year, minus 1. Engines with their own loop use it. |
| `PeriodAdjustment(AtStart, AtEnd)` | Deposits or withdrawals at the start and end of a period. |
| `PeriodRates(InterestRate, InflationRate)` | The rates a path picked. |

## Where to look in the code

`src/InterestEngine.Core/`:

| File | What's in it |
|---|---|
| `InterestEngineBase.cs` | The period calculation and the simulation. |
| `PeriodResult.cs`, `PeriodResultExtensions.cs` | The result, how its figures combine (`Combine`), and `Summarize`. |
| `ScenarioInterestEngine.cs` | The scenario engine, with `CalculateRandomRuns`, and the plain `ScenarioInterestEngine`. |
| `ScenarioRateSelector.cs` | The three paths: choice, independent and moving. A random path splits off its source here. |
| `SystemRandomSource.cs` | The seeded source and how it splits. |
| `Annuity.cs`, `DecimalPower.cs` | The annuity payment, and the powers and roots it shares with `AnnualRates` and plans. |
| `StandardNormal.cs` | The normal CDF and its inverse, in double precision: they shape random numbers, and turn historical rates into positions. |

The tests in `tests/InterestEngine.Core.Tests` include closed-form checks, Monte Carlo checks of the random paths, and
`TestSupport/Oracle.cs`. `TestSupport/Summaries.cs`, shared with every engine's tests, checks summaries against a table
of how every money figure combines.
