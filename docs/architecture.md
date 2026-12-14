# Architecture

How the projects fit together, and the patterns every engine follows. Read [README.md](README.md) first for the
vocabulary.

## Layers

```
Core  ←  Loan
Core  ←  Tax  ←  CompoundInterest, Pension
Core, Tax, Loan  ←  Mortgage
all engines  ←  Plan
Core, Tax  ←  Data
all of the above, Plan and Data included  ←  Runner  ←  Web, ConsoleApp
```

- **Core** knows nothing about money products or taxes: it defines what an engine is, how rates are picked, how a
  period is calculated, and how scenarios and random runs work.
- **Tax** holds tax rules and pure tax calculations (brackets, credits, the own home, box 3 with debts). It depends
  only on Core (for `Indexation`).
- **Data** holds the ready-made tax systems (presets), a JSON file per country with a version for every year of figures,
  and builds the `TaxSystem`s the engines take (see [data.md](data.md)). It also holds the history of inflation and
  interest rates per country, with the ranges it suggests and how its rates moved (see [rates.md](rates.md)). It
  depends only on Core and Tax, and no engine depends on it: an engine takes a `TaxSystem` and a `Rate`, whether they
  came from the data or were made in code.
- **The engines** (compound interest, loan, mortgage, pension) each calculate one financial product. All but the loan
  use Tax for their own tax treatment; a loan on its own is untaxed, and in a plan it counts as a box 3 debt.
- **Plan** runs several engines together for one household.
- **Runner** sits between the front ends and the engines: the settings a page or a command edits and their checks, the
  engine options they become, calculations that take the three scenarios and, when asked, the random runs one at a time,
  and reports (see [runner.md](runner.md)). It knows no web framework, so it is tested like the rest, and a front end of
  another kind can stand on it as well. Its limits against typing errors are the website's: a front end may leave them
  out, and the engines' own rules are checked either way. It covers the four engines and the plan, the settings they
  share (random futures, the start year, and the history their rates are suggested from), and named inflation settings
  and tax settings that every engine picks one of and takes a copy of. It also holds everything a visitor set as one
  settings file or link, with lists of named engines and settings, reads it back item by item, and gives every
  combination of its engines and settings, to take to another device or run in the console app.
- **Web** is the website (see [web.md](web.md)): Blazor WebAssembly pages that edit the Runner's settings, with a
  picker of named engines on every page, a Settings page for the ones they share and the lists they pick from, and an
  Export page that takes all of them or some to another device, show their problems
  in the visitor's language, and draw its reports. It depends on Runner only. It is released as a container image
  that does nothing but serve the published files, from this repository's workflows (see
  [web.md](web.md#deploying)).
- **ConsoleApp** is the command line (see [console.md](console.md)): a program, `interestengine`, that builds the
  Runner's settings from words, a website settings file or a share link, runs them through the same runners without the
  limits against typing errors, one run per combination of a file's engines and settings when asked, and writes the
  reports to CSV files. It depends on Runner only. It is released as one
  native program per platform, compiled ahead of time, when a version tag is pushed (see
  [console.md](console.md#releasing)).

Nothing depends on Web or ConsoleApp, only they depend on Runner, only Runner depends on Plan and Data, and the engines
don't depend on each other, with one exception: the mortgage is built from loans, so Mortgage depends on Loan.

## The engine contract

Every engine implements `IInterestEngine<TResult>` (Core):

```csharp
Period Period { get; }
TResult CalculateFinal(decimal startingAmount, int periods);
TResult CalculateFinal(decimal startingAmount, IReadOnlyList<PeriodInput> periods);
IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, int periods);
IReadOnlyList<TResult> CalculatePeriods(decimal startingAmount, IReadOnlyList<PeriodInput> periods);
IInterestSimulation<TResult> StartSimulation(decimal startingAmount);
```

`StartSimulation` returns an `IInterestSimulation<TResult>`: a step-by-step calculation with `Next(PeriodInput?)`,
`Adjust(decimal)`, `Results` and `PeriodsCompleted`. The batch methods simply run a fresh simulation
(`SimulationExtensions.Run`), so a step-by-step run and `CalculatePeriods` always give identical results; tests check
this for every engine.

A `PeriodInput` can, for one period:

- override the interest rate and the inflation, as fixed rates or ranges;
- add a deposit or withdrawal at the start of the period (`AdjustmentAtStart`) or at its end (`AdjustmentAtEnd`).

`Adjust` adds to the start of the next period and accumulates.

What the starting amount means differs per engine:

| Engine | Starting amount |
|---|---|
| Pot | its balance |
| Loan | the amount borrowed |
| Mortgage | the amount borrowed |
| Pension | the capital both routes start with |
| Plan | the cash at the start |

## One scenario or four

Each engine has two calculators:

- **`…Calculator`** follows *one* scenario and returns `TResult : PeriodResult`. It takes an optional `IRateSelector`.
  Without one it accepts fixed rates only and throws for a range.
- **`Scenario…Calculator`** derives from `ScenarioInterestEngine<TResult>`, which takes a factory
  `selector => new …Calculator(options, selector)`. It builds four engines, each with a `ScenarioRateSelector`, and
  runs them in lock-step. Each period returns a `ScenarioResult<TResult>` with `Minimum`, `Maximum`, `Average` and
  `RandomRuns` (`Random` is run 0, to illustrate a single path).
  - The random engine runs every random run as a separate simulation of the same engine instance.
  - Every random run draws from a random source of its own, split off the given one in run order. So the same seed
    reproduces the same runs, and a run doesn't depend on the other runs or on how many there are.
  - `CalculateRandomRuns` gives the same random runs one at a time, keeping only the run it's calculating, for
    calculations too big to keep whole.

A percentile of one figure in one period comes from `RandomRuns.Distribution(r => …)`. A line through the 10th
percentile of every period is a band, not a path: the runs at the 10th percentile differ from period to period. Which
percentiles a front end shows is the Runner's: bands, the middle share of the runs with the same share left out on
either side, each with at least ten runs beyond its edges (see [runner.md](runner.md#bands)).

## Rate selection

An `IRateSelector` starts one `IRatePath` per simulation (`StartPath(period)`). The path's `Next(interestRate,
inflationRate)` is called once per period and returns the concrete `PeriodRates`. Whatever carries over between periods
(where a random rate currently is) lives in the path, so it never leaks between calculations.

| Selector / path | Picks |
|---|---|
| `FixedRateSelector` (the default) | fixed rates; throws for a range. Public, so an engine built from engines can give it to the engines inside it |
| `ScenarioRateSelector`, `Minimum` | lowest interest, highest inflation |
| `ScenarioRateSelector`, `Maximum` | highest interest, lowest inflation |
| `ScenarioRateSelector`, `Average` | midpoints |
| `ScenarioRateSelector`, `Random`, `RateMovement.Independent` | fresh uniform values every period |
| `ScenarioRateSelector`, `Random`, any other `RateMovement` (default: correlation 0.2, persistence 0.6 a year, from history) | values that move together and keep part of where they were; every period's value is still uniform over its range |
| `AnnualRateSelector` | wraps another selector: picks the *annual* value first, then converts it to a rate per period |

Picking before converting keeps the meaning of an annual range: 0–10 % a year averages 5 % a year.

**A path picks first.** Every engine asks its path for the rates before it changes anything, and a path that rejects a
rate is left as it was. So a `Next` that throws, for a range without a selector, leaves the simulation untouched.

## Writing a simple engine: `InterestEngineBase<TResult>`

A one-balance engine derives from `InterestEngineBase<TResult>` (Core), which runs the periods, picks the rates and
works out the real values. It has two hooks:

- `GetScheduledAdjustment(PeriodContext context)`: the engine's own deposits or payments for the period, at its start
  and end, on top of those passed in. The context holds what is known before calculating:
  - the period number and the opening balance;
  - the period's interest and inflation rates;
  - the inflation of the year before (`PreviousYearInflationRate`);
  - the adjustments passed in;
  - the previous result.
- `CreateResult(PeriodResult result, PeriodContext context, PeriodAdjustment scheduled)`: turns the calculated figures
  into the engine's own result record.

The period itself is always calculated the same way:

```
balance before interest = opening + adjustments at start (passed in + scheduled)
interest                = balance before interest × period rate
closing                 = balance before interest + interest + adjustments at end
price index             = previous index × (1 + period inflation)
```

These engines are built this way:

- `CompoundInterestCalculator` (the pot), and `StandardInterestEngine` (Core's plain engine);
- `LoanCalculator`, a loan, which is also every loan part of a mortgage;
- `PotCalculator` (internal), one route of a pension.

The loan and the pension pot work out an annuity with Core's `Annuity.Payment`.

Anything an engine must remember across periods is carried *in its results*, read back through `context.Previous`, not
in the engine:
- `CompoundInterestPeriodResult.PlannedContribution`, the basis of next year's raise;
- `TaxPosition`, the state of the capital taxes.

## Engines built from engines

Three engines combine several inner engines. They implement `IInterestEngine<TResult>` directly, with a simulation of
their own:

| Engine | Inner engines |
|---|---|
| `MortgageCalculator` | one `LoanCalculator` per loan part |
| `PensionCalculator` | two `PotCalculator`s: the pension pot and the alternative |
| `PlanCalculator` | cash and every pot (`CompoundInterestCalculator`), every loan (`LoanCalculator`), every mortgage (`MortgageCalculator`), every pension (`PensionCalculator`) |

They share one pattern, which keeps every inner engine in the same market:

1. The outer simulation starts **one** rate path.
2. Every period it asks that path **once** for the rates.
3. It hands them to each inner engine as **fixed** rates in a `PeriodInput`. The mortgage and the plan hand over
   *annual* rates, and each inner engine converts them for its own periods: a mortgage's loan parts with the mortgage's
   convention.
4. The inner engines are built with `FixedRateSelector`, which accepts fixed rates only, so they never draw random
   numbers of their own.

As a result every loan part, both pension routes and every account of a plan see the same inflation, also in a random
run. A combined engine with one inner engine reproduces the standalone engine exactly, same seed included. The plan has
several rate ranges (savings, investments, mortgage follow-up rate, pension return), so its path picks one *position*
from 0 to 1 and places every range at it: all rates move together, as one market factor.

The currency goes the same way, as one engine calculates in one currency: the mortgage gives its own to every loan part,
the pension to both pots, and the plan to its cash. A plan's accounts keep the currency of their own options, which the
plan doesn't check yet; with `EUR` the only currency, they can't differ.

An outer engine that runs its own loop works out the inflation of the year before from its own results with
`PeriodResultExtensions.PreviousYearInflationRate(results, period)`. It's the same figure `InterestEngineBase` puts in
`PeriodContext`.

## Stateless calculators, stateful simulations

A calculator holds only its checked settings, and every calculation's state lives in its simulation. This is what
lets `ScenarioInterestEngine` run 1,000 random runs on one engine instance, and lets callers reuse a calculator
freely. A simulation is not thread-safe; a calculator can be shared.

## Results and money

- Every result derives from `PeriodResult` and adds its own figures. The specialized record's constructor
  takes the calculated `PeriodResult` (`[SetsRequiredMembers]`).
- Money is an `Amount(Nominal, Real)`, deflated at the moment it moves (start or end of the period).
- **Currency.** An engine calculates in one `Currency`, set on its options (`EUR` unless set). `PeriodResult.Currency`
  says which, for every amount in the result, so an `Amount` has none of its own. It is `required`, so an engine that
  builds a `PeriodResult` itself can't forget it; `InterestEngineBase` copies it from its options. A summary keeps it.
  Nothing converts or compares currencies yet.
- Results compare by value, nested collections included, so tests can compare whole runs with `ShouldBe`.
- Every result carries running totals (`TotalAdjustments`, `TotalInterest`, and per engine `TotalPayments`,
  `TotalTax` …).
- **Summaries.** `PeriodResultExtensions.Summarize` folds the results of consecutive periods into one result of the
  same type, as one longer period. The rules live with the figures:
  - `PeriodResult` has a protected virtual `Combine(next)` for the base figures, and every result record overrides it
    for its own: `new X(base.Combine(next)) { … }`.
  - Nested results (loan parts, the pension's alternative, the plan's cash and accounts) combine through `Summarize`
    again.
  - There's no reflection, because a name can't tell a flow from a figure of a moment: `HomeValue`, `Equity`,
    `DeferredTax` and `Advantage` are amounts that must not be summed.
  - `PeriodCount` and `FirstPeriodNumber` say which periods a result covers, so summaries of summaries are checked to
    follow on. A derived result that doesn't override `Combine` can't be summarized.
- `CalculatePeriods` keeps every result of every period of every run. 1,000 runs of 360 months is about 100 MB of
  plain `PeriodResult`s; a plan with several accounts holds several times that (the docs' plan example, 1,000 runs of
  40 years, about 2.8 GB). `CalculateRandomRuns` keeps one run at a time.

## Taxes across the projects

The **Tax** project defines the rules and the calculations; it keeps no state.

- `TaxSystem` holds one country's rules over calendar years. The ready-made ones come from `InterestEngine.Data`
  (`TaxSystemPresets`).
- `Taxation` describes one taxpayer.
- `TaxYear` is the bookkeeping of one year: how far amounts and incomes have grown, the own income, and the rules that
  apply.
- `CapitalTaxPosition` is the state of the capital taxes on one pot: cost basis, losses carried forward, the figures of
  the year.

Each **engine** owns its tax step and settles it once a year, at the end of the last period of every calculation year:

| Engine | Tax step | What it does |
|---|---|---|
| `CompoundInterestCalculator` | capital taxes (box 3) of its asset class | carries a `CapitalTaxPosition` in its results |
| `MortgageCalculator` | `HomeOwnerTax` (internal) | the interest deduction and the imputed rent, against the owner's own income |
| `PensionCalculator` | `PensionTax` (internal) | deducts contributions, taxes payouts, and taxes the alternative in box 3 |
| `PlanCalculator` | one joint income tax per year for all its pensions and its own home, one per partner for fiscal partners; one capital tax calculation per year for the household (box 3 under Dutch rules) | `TaxSystem.CapitalTaxOn` on its pots, cash and homes that aren't the own home, minus its debts, paid from cash; the pots' engines keep only their taxes on realized gains |

The loan has no tax step: interest on consumer credit isn't deductible, and a loan alone has nothing for box 3 to
lower; the plan counts it as a debt in the household's box 3. A mortgage's loan parts are untaxed too; the mortgage
settles their interest deduction itself.

Engines calculated on their own each tax against the own income alone, so two engines don't share brackets; the plan's
joint calculation is the exception. Tax amounts are in money of the first year of the calculation and grow with
`TaxSystem.AmountsIndexation`, using the calculation's own inflation, so every scenario is taxed its own way. See
[tax.md](tax.md).

What an engine hands to a tax calculation says its currency: an `Income` and a `CapitalHolding` each have a `Currency`
(`EUR` unless set). The amounts of a `TaxSystem` have none: they are in euros, as every preset is.

## Validation and exceptions

Every constructor validates all of its options up front and throws:

- `ArgumentNullException` for a missing argument;
- `ArgumentOutOfRangeException` for a value out of range (a negative amount, a share above 1, an undefined enum
  value);
- `ArgumentException` for an invalid combination (a range without a selector, a rule naming an account that isn't in
  the plan).

After construction, `Next` throws only when a path rejects a rate passed in, or when the pension's contribution callback
returns a negative amount. Either way the simulation is left as it was.

## Determinism

- **Seeded runs.** `SystemRandomSource(seed)` gives reproducible runs; without a seed they're unpredictable.
- **A source per path.** Every random path, one per calculation and so one per run, draws from a source split off the
  given one (`IRandomSource.Split`), in the order the paths start. So run *r* is the same calculated alone
  (`CalculateRandomRuns`) as among the others, and the same with 200 runs as with 1,000; runs could be spread over
  threads without changing a number.
- **Fixed rates draw nothing** under the independent movement, so adding a fixed-rate account doesn't change the
  random draws of the others.
- **Moving paths keep drawing.** A path under a moving `RateMovement` draws both shocks every period, so its hidden
  positions keep moving even under fixed rates.
- **Same seed, same markets.** Two plans with the same seed see the same markets, whatever their number of runs, so
  strategies can be compared run by run.
