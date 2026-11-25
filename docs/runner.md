# InterestEngine.Runner

What a web page needs between its form and the engines: the settings the page edits, the checks on them, the engine
options they become, a calculation that runs the scenarios and the random runs one at a time while the page stays
responsive, and a report of what to show. It knows no web framework, so everything that can go wrong without a browser
is tested with plain xUnit, like the rest of the solution, and the web project on top of it stays thin.

It covers the four engine pages: compound interest, mortgage, pension and loan. The plan follows in a later round.

## How a calculation goes

```
settings  →  Check()  →  ToOptions()  →  runner  →  report
```

1. **Settings.** A page edits one settings object: plain values, mutable so a form can bind to them. The defaults are
   the page's worked example.
2. **Checks.** `Check()` returns the problems before any engine sees the settings. Every rule an engine would reject is
   caught here first, plus a few limits against typing errors.
3. **Options.** `ToOptions()` turns the settings into the engine's own options record.
4. **Runner.** `…Runner.RunAsync` calculates. With fixed rates it is one path with the plain calculator. With a range
   it is the three scenarios in full, then the random runs one at a time.
5. **Report.** The headline figures, the scenario paths, an example run and percentile bands.

## Types

| Type | What it is |
|---|---|
| `CompoundInterestSettings`, `MortgageSettings`, `PensionSettings`, `LoanSettings` | One page's settings each; they implement `IEngineSettings`. |
| `RateSetting` | A rate as a page edits it (below). |
| `GrowthSetting` | How an amount changes each year: it stays the same, rises with prices, or a custom increase plus a share of inflation. Becomes an `Indexation`. |
| `ScenarioSettings` | The random runs: how many ("futures to try", 1,000 unless set), the seed (42) and how the rates move. |
| `IncomeSetting` | An income for the taxes: an amount, its growth, and the calendar years it is earned in. |
| `TaxPreset` | The tax systems a page can choose; for now only `Netherlands`, which is `TaxSystem.Netherlands`. |
| `SettingsIssue`, `IssueKind` | A problem with one setting: its path, the rule it breaks, and the rule's limit. |
| `InvalidSettingsException` | Thrown when settings with problems are calculated. |
| `CompoundInterestRunner`, `MortgageRunner`, `PensionRunner`, `LoanRunner` | Calculate one page's settings. |
| `RunnerOptions`, `RunProgress<TReport>` | How a calculation shares the thread, and how far it is. |
| `RunEstimate`, `EstimateTier` | How long a calculation will take, and which notice goes with it. |
| `ScenarioReport<TResult>`, `Figure<TResult>`, `Percentiles`, `AmountPercentiles` | What a calculation gives, for any engine. |
| `CompoundInterestReport`, `MortgageReport`, `PensionReport`, `LoanReport` | One page's report: its figures and headline values. |
| `RunnerJson` | Settings as JSON, versioned. |

## Settings

- **Rates in plain terms.** The essentials ask for the expected rate ("5 % a year") and the advanced settings for how
  much it varies ("± 3 percentage points"). Together they make the engine's range, 2–8 %. A `RateSetting` stores the
  range itself (`Minimum`, `Maximum`), and `Expected` and `Variation` are worked out from it: setting one keeps the
  other. So a range that isn't symmetric loses nothing, and a variation of 0 is a fixed rate. Rates are fractions, as
  everywhere: 0.05 is 5 %.
- **What isn't used isn't checked.** The custom values of a growth that isn't custom, the asset class of an untaxed pot
  and the incomes of an untaxed mortgage are ignored, so they can't block a calculation.
- **The pension's incomes follow from the years.** The salary is earned from the start until the year before
  retirement (`RetirementYear()`, the start year plus the years of saving). The state pension (AOW) starts in the state
  pension year, which is the retirement year unless set. So "years until you retire" moves both, and they can't
  disagree.
- **The mortgage's income** is the owner's income first, then any other incomes, and the state pension year.
- **A fixed-payment loan** has no term, so it runs until it is paid off; `TermInMonths` is how long it is calculated.
  The other repayment types take the term in periods: whole years for a loan paid yearly.
- **The defaults match the engines'** wherever the engine has one: rate conventions (effective, but nominal for the
  mortgage), contribution timing, the mortgage's 30-year term, the alternative's asset class.

## Checks

`Check()` reports each problem as a `SettingsIssue`: the path of the setting (`Years`, `Return` for a whole rate,
`ContributionGrowth.InflationLinkage`, `Scenarios.Runs`, `AdditionalParts[0].Principal`), the rule (`IssueKind`) and its
limit. It holds no texts. The web app turns an issue into a message in the visitor's language, so a new language needs
no change here.

- **Every rule of an engine** is caught first: a rate at or below −100 %, a range upside down, a term of no periods, a
  fixed-payment loan without a payment, additional mortgage parts that borrow more than the whole mortgage, negative
  incomes, an undefined choice, and so on. The tests pair every such check with the engine (or its options) rejecting
  the same settings.
- **A few limits against typing errors** go further than the engines:
  - rates at most 100 % a year;
  - at most 100 years (a mortgage or a loan part at most 50);
  - at most 100,000 random runs;
  - calendar years from 1900 to 2200 (`SettingsLimits`).

## Running

- **The random runs are the library's.** The runner takes them from the engine's scenario calculator one at a time
  (`ScenarioInterestEngine.CalculateRandomRuns`), seeded with `ScenarioSettings.Seed`, so they are exactly the runs
  `Scenario…Calculator` gives with the same seed. Every run draws from a random source of its own (see
  [core.md](core.md)), so the first runs of a calculation are the same whatever the number of runs.
- **Only what the page shows is kept.** The three scenarios and the first random run are kept in full. Of every other
  run only the figures its report records are kept, and only at the recorded periods:
  - every period of a yearly engine, or of a monthly calculation of ten years or less;
  - every year end otherwise.

  The last period is always recorded. The run itself is dropped. That is what lets a browser tab calculate thousands of
  runs that `CalculatePeriods` would have to hold whole.
- **The settings are copied** through JSON before the calculation starts, so a page may go on editing while it runs.
  The report keeps the copy and the JSON (`Snapshot`). A page compares the snapshot with the current settings to tell
  whether the results are out of date.
- **Staying responsive.** WebAssembly in a browser has one thread. The runner hands control back every
  `RunnerOptions.YieldInterval` (40 ms unless set), between runs.
- **Progress and cancelling.**
  - The runner reports a `RunProgress` after every random run, with the runs done, the time so far and an estimate of
    the time left.
  - Every `ProvisionalInterval` (a second unless set), a progress report also carries a provisional report of the runs
    done so far. Its runs are the first runs of the final report, so it only sharpens.
  - A cancellation stops the calculation before the next run.
  - With fixed rates there are no runs, and so no progress.

## Reports

`ScenarioReport<TResult>` is the same for every engine:

| Member | Meaning |
|---|---|
| `HasRanges` | Whether any rate was a range. |
| `Average` | Every period of the average scenario; with fixed rates the one path. |
| `Minimum`, `Maximum`, `ExampleRun` | Every period of those scenarios and of the first random run; `null` with fixed rates. |
| `Runs`, `Seed` | The random runs and their seed. |
| `RecordedPeriods` | The period numbers the bands are recorded at. |
| `Bands(figure)`, `AtEnd(figure)` | The percentiles of a figure at every recorded period, and at the last one. |
| `Yearly(path, period)` | A path summarized per year (`Summarize` on every 12 months), for a yearly table. |

A `Figure` picks an `Amount` from a result. Bands are `AmountPercentiles`: the 10th, 25th, 50th, 75th and 90th
percentile, nominal and real, as `Distribution.Percentile` works them out (Excel's `PERCENTILE.INC`). A page calls the
median *most likely*, P25–P75 the *likely range* and P10–P90 the *wide range*. With fixed rates all five are the path's
value.

Each engine's report records its own figures and adds the headline values a page writes its summary sentence from:

| Report | Figures | Headline values |
|---|---|---|
| `CompoundInterestReport` | balance, interest, contributions | final balance, interest earned, total contributions |
| `MortgageReport` | payment, debt, home value, equity (*overwaarde*), interest, tax benefit | first payment; the first year's net monthly cost; the payment after the fixed-rate period (*rentevaste periode*); total interest; total tax benefit; final equity |
| `PensionReport` | pension pot, the alternative, the advantage, net payouts | pot at retirement, first payout before and after tax, final advantage, total tax refunds |
| `LoanReport` | debt, interest, payments | first payment, total interest (the cost of the credit), total paid, the period it is paid off |

## The estimate

`RunEstimate.For(settings, deviceFactor)` says how long a calculation will take, before the visitor presses Calculate.

- **The formula.** It counts the paths (one with fixed rates, otherwise the three scenarios plus the runs), times the
  periods, times what one period costs in the browser, compiled ahead of time:

  | Engine | One period |
  |---|---|
  | Compound interest | 8.5 µs, or 10.6 µs taxed |
  | Loan | 9.6 µs |
  | Mortgage | 17.0 µs |
  | Pension | 19.5 µs |

- **The device factor.** `MeasuredFactor(estimated, actual)` gives the device factor from a finished calculation,
  clamped between 0.25 and 20. The web app remembers it, so the next estimate fits this device.
- **The notice.** `TierOf(estimate)` picks it: up to 15 seconds none (`Quick`), up to 90 seconds an amber one
  (`Long`), and above that a red one that suggests running the calculation on one's own computer (`TooLong`).

## JSON

`RunnerJson.Serialize` and `Deserialize` write and read settings as JSON. That is what the browser remembers, and
later what export and import use.

- **What's in it:** property names in camelCase, choices by name, and the format's `Version` (`CurrentVersion`, now 1).
  A later version is refused with `NotSupportedException`, and a setting missing from the JSON keeps its default.
- **What's left out:** worked-out values, such as a rate's expected value.
- **How it's built:** the JSON code is generated at compile time (`RunnerJsonContext`), and the project is marked
  `IsAotCompatible`, because the web app runs it compiled ahead of time in WebAssembly, where reflection is out.

## Left out

- The plan: its settings, references between items, checks and report come in the next round.
- Messages for the issues: the web app writes them, in English and Dutch.
- Tax rules of one's own: only the Dutch preset, readable but not editable.
- Spreading the runs over Web Workers. The runs don't depend on each other, so they could be split without changing a
  number.
- A memory limit. Every recorded value is kept, as a `decimal` nominal and real, for every run. A monthly calculation
  of ten years records 120 months, so 100,000 runs of a ten-year mortgage (six figures) keep about 2 GB. The estimate
  shows the red notice for that, but nothing stops it.

## Where to look in the code

`src/InterestEngine.Runner/`:

| Location | What's there |
|---|---|
| `Settings/` | The settings classes, `RateSetting`, `GrowthSetting`, `ScenarioSettings`, `IncomeSetting`, `TaxPreset`, the issues, `RunnerJson`, and `Checks.cs` with the rules every settings class uses. |
| `Running/ScenarioRunner.cs` | The calculation for every engine: the copy, the scenarios, the runs one at a time, the recorded figures, progress, yielding and cancelling. |
| `Running/Runners.cs` | Each engine's runner: its calculators, starting amount, period and report. |
| `Running/RunEstimate.cs` | The estimate and its tiers. |
| `Reports/` | `ScenarioReport`, the figures and percentiles, and each engine's report. |
| `tests/InterestEngine.Runner.Tests` | Per settings class the defaults, the options, the checks and the engine rules they catch; per runner the paths, the library's runs and bands, and the headline values; progress, provisional reports and cancelling; the estimate; JSON round trips. |
