# InterestEngine.Runner

What a web page needs between its form and the engines: the settings the page edits, the checks on them, the engine
options they become, a calculation that runs the scenarios and, when asked, the random runs one at a time while the page
stays responsive, and a report of what to show. It knows no web framework, so everything that can go wrong without a browser
is tested with plain xUnit, like the rest of the solution, and the web project on top of it stays thin.

It covers the four engine pages (compound interest, mortgage, pension and loan) and the plan page; the plan's settings
need a few things of their own, described under [The plan](#the-plan).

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
   it is the three scenarios in full, then, when the settings include them, the random runs one at a time.
5. **Report.** The headline figures, the scenario paths, and with random runs an example run and percentile bands.

## Types

| Type | What it is |
|---|---|
| `CompoundInterestSettings`, `MortgageSettings`, `PensionSettings`, `LoanSettings`, `PlanSettings` | One page's settings each; they implement `IEngineSettings`. |
| `CashSetting`, `TaxpayerSetting`, `CashFlowSetting`, `RealTargetSetting`, `MomentSetting`, `AccountSetting` (`PotSetting`, `LoanAccountSetting`, `DebtSetting`, `PensionAccountSetting`), `HomeSetting`, `MortgageSetting`, `MilestoneSetting` (`GoalSetting`, `PurchaseSetting`), `RuleSetting` (`SaveSetting`, `ContributeSetting`) | What a plan holds (see [The plan](#the-plan)). |
| `PlanMapping` | A plan's engine options, with the engine object of every account and milestone by id. |
| `RateSetting` | A rate as a page edits it (below). |
| `GrowthSetting` | How an amount changes each year: it stays the same, rises with prices, or a custom increase plus a share of inflation. Becomes an `Indexation`. |
| `ScenarioSettings` | The random runs: whether to take them at all (off unless set), how many ("futures to try", 1,000 unless set), the seed (42) and how the rates move. |
| `IncomeSetting` | An income for the taxes: an amount, its growth, and the calendar years it is earned in. |
| `TaxPreset` | The tax systems a page can choose; for now only `Netherlands`, the newest Dutch version of the presets (`TaxSystemPresets.Newest(Country.Netherlands)`, see [data.md](data.md)). |
| `SettingsIssue`, `IssueKind` | A problem with one setting: its path, the rule it breaks, and the rule's limit. |
| `InvalidSettingsException` | Thrown when settings with problems are calculated. |
| `CompoundInterestRunner`, `MortgageRunner`, `PensionRunner`, `LoanRunner`, `PlanRunner` | Calculate one page's settings. |
| `RunnerOptions`, `RunProgress<TReport>` | How a calculation shares the thread, and how far it is. |
| `RunEstimate`, `EstimateTier` | How long a calculation will take, and which notice goes with it. |
| `ScenarioReport<TResult>`, `Figure<TResult>`, `Percentiles`, `AmountPercentiles` | What a calculation gives, for any engine. |
| `CompoundInterestReport`, `MortgageReport`, `PensionReport`, `LoanReport`, `PlanReport` | One page's report: its figures and headline values. |
| `MilestoneOutcome` | How likely a plan's milestone is, and when it comes. |
| `RunnerJson` | Settings as JSON, versioned. |

## Settings

- **Rates in plain terms.** The essentials ask for the expected rate ("5 % a year") and the advanced settings for how
  much it varies ("± 3 percentage points"). Together they make the engine's range, 2–8 %. A `RateSetting` stores the
  range itself (`Minimum`, `Maximum`), and `Expected` and `Variation` are worked out from it: setting one keeps the
  other. So a range that isn't symmetric loses nothing, and a variation of 0 is a fixed rate. Rates are fractions, as
  everywhere: 0.05 is 5 %.
- **What isn't used isn't checked.** The custom values of a growth that isn't custom, the asset class of an untaxed pot,
  the incomes of an untaxed mortgage and the settings of random runs that are off are ignored, so they can't block a
  calculation.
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

- **Random runs only when asked.** With a range, the three scenarios alone are quick: the middle of every range, and
  every rate at its worst or at its best every period. Compiled ahead of time, the example pages take milliseconds. The
  random runs show what is likely between those edges, but a thousand of them take a thousand times as long, so they
  are off unless `ScenarioSettings.IncludeRandomRuns`, and a page offers them with a word on what they add.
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
  - With fixed rates, and without random runs, there are no runs, and so no progress.

## Reports

`ScenarioReport<TResult>` is the same for every engine:

| Member | Meaning |
|---|---|
| `HasRanges` | Whether any rate was a range. |
| `HasRandomRuns` | Whether the bands come from random runs. |
| `Average` | Every period of the average scenario; with fixed rates the one path. |
| `Minimum`, `Maximum` | Every period of those scenarios; `null` with fixed rates. |
| `ExampleRun` | Every period of the first random run; `null` with fixed rates and without random runs. |
| `Runs`, `Seed` | The number of random runs (0 without them) and their seed. |
| `RecordedPeriods` | The period numbers the bands are recorded at. |
| `Bands(figure)`, `AtEnd(figure)` | The percentiles of a figure at every recorded period, and at the last one. |
| `Yearly(path, period)` | A path summarized per year (`Summarize` on every 12 months), for a yearly table. |

A `Figure` picks an `Amount` from a result. Bands are `AmountPercentiles`: the 10th, 25th, 50th, 75th and 90th
percentile, nominal and real, as `Distribution.Percentile` works them out (Excel's `PERCENTILE.INC`). A page calls the
median *most likely*, P25–P75 the *likely range* and P10–P90 the *wide range*. With fixed rates all five are the path's
value. Without random runs all five are the average scenario's value, so the headline values are the *expected* case,
and a page takes the range from the minimum and maximum scenarios: the *worst* and the *best case*.

Each engine's report records its own figures and adds the headline values a page writes its summary sentence from:

| Report | Figures | Headline values |
|---|---|---|
| `CompoundInterestReport` | balance, interest, contributions | final balance, interest earned, total contributions |
| `MortgageReport` | payment, debt, home value, equity (*overwaarde*), interest, tax benefit | first payment; the first year's net monthly cost; the payment after the fixed-rate period (*rentevaste periode*); total interest; total tax benefit; final equity |
| `PensionReport` | pension pot, the alternative, the advantage, net payouts | pot at retirement, first payout before and after tax, final advantage, total tax refunds |
| `LoanReport` | debt, interest, payments | first payment, total interest (the cost of the credit), total paid, the period it is paid off |
| `PlanReport` | net worth | final net worth, each milestone's chance and month, total taxes (see [The plan](#the-plan)) |

## The estimate

`RunEstimate.For(settings, deviceFactor)` says how long a calculation will take, before the visitor presses Calculate.

- **The formula.** It counts the paths (one with fixed rates, otherwise the three scenarios, plus the random runs when
  they are included), times the periods, times what one period costs in the browser, compiled ahead of time:

  | Engine | One period |
  |---|---|
  | Compound interest | 8.5 µs, or 10.6 µs taxed |
  | Loan | 9.6 µs |
  | Mortgage | 17.0 µs |
  | Pension | 19.5 µs |
  | Plan, per month | 8 µs, plus 7 µs per pot, loan or debt, 3 µs per pension, 12 µs per mortgage (of the homes owned and to buy), and 10 µs when taxed |

  For the docs' example the plan's parts add up to the 66 µs measured. A plan month costs as much as several engine
  periods, which is why a plan takes 200 runs unless set.

- **The device factor** corrects the estimate for this device. It is kept between 0.25 and 250: a development build
  runs the engines in the interpreter, about a hundred times slower than the published site, and its estimates should
  fit too.
  - `MeasureDevice(duration)` measures it before any calculation has: the random runs of a sample (the compound interest
    example over ten years) for some tens of milliseconds, against what they cost where the engines were measured.
  - `MeasuredFactor(estimated, actual)` gives it from a finished calculation, and `MeasuredFactor(settings, progress)`
    from one under way or cancelled: the time so far over the estimate of the scenarios and the runs done.
  - The web app remembers it, so the next estimate fits this device.
- **The notice.** `TierOf(estimate)` picks it: up to 15 seconds none (`Quick`), up to 90 seconds an amber one
  (`Long`), and above that a red one that suggests running the calculation on one's own computer (`TooLong`).

## The plan

The plan page edits one `PlanSettings`: a household month by month, as [plan.md](plan.md) describes it. A new instance
is an empty plan, and `PlanSettings.Example()` is that page's example of saving for a first home.

### Items and ids

- **Ids.** The engine refers to an account or a milestone by the object itself. A form can't: it edits one item at a
  time, and the JSON the browser keeps holds no objects. So every account and milestone carries an `Id`, unique among
  them, and the rules, goals, purchases, withdrawals and moments refer to it by id. Its name can then change freely.
- **The lists.** `Accounts` holds pots, loans, debts and pensions; `Milestones` holds savings goals and purchases;
  `Rules` holds saving and paying into a pension. The JSON writes each item with its `kind` (`pot`, `loan`, `debt`,
  `pension`, `goal`, `purchase`, `save`, `contribute`).
- **Homes.** `Homes` are owned from the start. A home still to buy sits inside its purchase (`PurchaseSetting.Home`),
  because it belongs to that purchase and nothing else refers to it.
- **A debt without a term**, such as a debt to family, is what is owed plus a monthly repayment. The plan has no
  account of that kind, so the mapping makes it a pot below zero, without an asset class so box 3 counts it as a debt,
  and a `Repay` rule ahead of the choices. Only that repayment pays it off. Rules, goals, purchases and withdrawals
  refer to pots only, because saving into a pot below zero wouldn't stop at zero.
- **Moments.** A page picks a moment as the start, a month of a calendar year, January of a calendar year, the month a
  milestone is reached, or never (`MomentSetting`). The mapping counts the calendar year and month from `StartYear`: in
  a plan from 2026, March 2027 is plan month 15 and 2030 is plan year 5. A moment can't come before the start year.
- **Taxes.** With `Taxed` (on unless set), the first taxpayer (`You`) and the fiscal partner (`Partner`, if any) are
  taxed under the preset from the start year. An untaxed plan has no taxation, and leaves out what only the taxes use:
  the preset, the taxpayers and the asset classes aren't checked. Who holds a pension only matters for the taxes, so in
  an untaxed plan a pension the partner holds is simply the household's. The net income worked out by the taxes, and a
  contribution that pays as much as can be deducted (the *jaarruimte*), need the taxes.

`Map()` gives a `PlanMapping`: the engine's `PlanOptions`, with the engine object of every account and milestone by id.
A page uses it to find an account's figures in a result (`Accounts`, `Of(account)`) and a milestone in `Milestones`.
`ToOptions()` gives the options alone.

### Checks

Besides every value, the checks catch every rule of the plan engine, and the tests pair each with the engine rejecting
the same settings:

- an id is required and unique among the accounts and milestones (`Duplicate`); a name is unique among the accounts and
  mortgages, among the homes, and among the milestones. Of two, the second is reported;
- every id refers to an item of the right kind (`UnknownReference`), so a goal can't count a pension;
- a milestone only waits for one before it (`NotEarlier`), as the engine checks them in list order;
- there is one own home at most (`TooManyOwnHomes`), as a home can't be sold yet;
- of a purchase's mortgages, exactly one borrows the rest of the price (`OneMortgageBorrowsTheRest`), and the others
  fit in the price after the down payment;
- a rule that also takes from pots has an amount or a target (`RequiresAmountOrTarget`), and doesn't take from the pot
  it saves into (`PaysFromItself`);
- an item with a real target rises with prices (`MustFollowInflation`);
- what needs the taxes (`RequiresTaxes`) or a fiscal partner (`RequiresPartner`) has them.

### Editing

The plan builder edits one item at a time, so the settings help it keep the references whole:

- `UsesOf(id)` lists the paths that refer to an item, such as `Rules[0].AccountId` or `Milestones[1].NotBefore`, in
  the order of the settings. A page shows them before it removes the item.
- `Remove(id)` takes an item out with what can't stay without it. The rules that save into it or pay into it go, and
  its id leaves every list. A goal left without pots goes too. A moment that waited for a milestone that goes opens up:
  a start becomes the plan's start, an end becomes never.
- `NextId(prefix)` gives a new id: the prefix and the lowest number no item uses, such as `pot-2`.

### The report

`PlanRunner.RunAsync` calculates like the engine runners, with the runs of `ScenarioPlanCalculator`. When random runs
are included, a plan takes 200 unless set (`PlanSettings.DefaultRuns`). Of every run it keeps net worth at the recorded
periods, and also the month each milestone is reached in and the run's total taxes. So the `PlanReport` has:

- `Milestones`: for each milestone the share of the runs that reach it, and the percentiles of the month they do
  (`MilestoneOutcome`). Without random runs the share is 1 or 0, and the month the average scenario's (with fixed rates
  the one path's).
- `TotalTaxes`: every run's taxes added up first, refunds counted, and then the percentiles. They describe whole runs,
  which adding up the months' percentiles wouldn't. Without random runs, the average scenario's total.
- `MonthReached(path, id)`: the month a path reaches a milestone in, so a page can say when the worst and the best case
  reach it.
- `FinalNetWorth`, the bands of net worth (`NetWorth`), and the mapping, to find the accounts in the scenario paths and
  the example run.

A provisional report covers the runs done so far, its milestones and taxes included.

## JSON

`RunnerJson.Serialize` and `Deserialize` write and read settings as JSON. That is what the browser remembers, and
later what export and import use.

- **What's in it:** property names in camelCase, choices by name, and the format's `Version` (`CurrentVersion`, now 1).
  A later version is refused with `NotSupportedException`, and a setting missing from the JSON keeps its default.
- **What's left out:** worked-out values, such as a rate's expected value.
- **How it's built:** the JSON code is generated at compile time (`RunnerJsonContext`), and the project is marked
  `IsAotCompatible`, because the web app runs it compiled ahead of time in WebAssembly, where reflection is out.

## Left out

- Messages for the issues: the web app writes them, in English and Dutch.
- Bands per account in the plan. Of every run it keeps net worth, the milestones and the taxes, so a page shows an
  account's own figures for the scenarios and the example run only.
- Paying off a debt faster than its repayment: the engine's `Save` into a pot below zero wouldn't stop at zero. A loan
  or debt taken out during the plan isn't covered either, as no milestone borrows.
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
| `Settings/Plan/` | The plan's settings: `PlanSettings.cs` (the values, the example, ranges and periods), `PlanSettings.Mapping.cs` (`Map`), `PlanSettings.Checks.cs` (`Check`), `PlanSettings.Editing.cs` (`UsesOf`, `Remove`, `NextId`), the items (`PlanItems.cs`, `PlanAccounts.cs`, `PlanHomes.cs`, `PlanMilestones.cs`, `PlanRules.cs`) and `PlanMapping`. |
| `Running/ScenarioRunner.cs` | The calculation for every engine: the copy, the scenarios, the runs one at a time, the recorded figures, the hook through which a report keeps more of every run, progress, yielding and cancelling. |
| `Running/Runners.cs` | Each engine's runner: its calculators, starting amount, period and report. |
| `Running/PlanRunner.cs` | The plan's runner, and `PlanRun`: the mapping of the copy, and the milestones and taxes it keeps of every run. |
| `Running/RunEstimate.cs` | The estimate and its tiers. |
| `Reports/` | `ScenarioReport`, the figures and percentiles, and each page's report. |
| `tests/InterestEngine.Runner.Tests` | Per settings class the defaults, the options, the checks and the engine rules they catch; per runner the paths, the scenarios alone without random runs, the library's runs and bands, and the headline values; progress, provisional reports and cancelling; the estimate and the device factor; JSON round trips. For the plan (`Plan…Tests`) also the mapping of every item and moment, the editing, and the milestones and taxes over the runs; `TestSupport/PlanSamples.cs` holds its plans. |
