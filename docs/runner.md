# InterestEngine.Runner

What a front end needs between its settings and the engines: the settings a page edits, the checks on them, the engine
options they become, a calculation that runs the scenarios and, when asked, the random runs one at a time while the page
stays responsive, and a report of what to show. It knows no web framework, so everything that can go wrong without a browser
is tested with plain xUnit, like the rest of the solution, and the web project on top of it stays thin. The console app
stands on it too (see [console.md](console.md)): it builds the same settings from a command, runs them through the same
runners and writes the reports to files, so a command calculates exactly what a page does.

It covers the four engine pages (compound interest, mortgage, pension and loan) and the plan page; the plan's settings
need a few things of their own, described under [The plan](#the-plan). It also holds everything a visitor set as one
settings file, or a link: the shared settings, lists of named inflation settings and tax settings, and lists of named
engines of every kind. A file goes to another device and is read back there, item by item, and the console app runs
every combination of its engines, tax settings and inflation settings at once (see [Settings files](#settings-files)).

## How a calculation goes

```
settings  →  Check()  →  ToOptions()  →  runner  →  report
```

1. **Settings.** A page edits one settings object: plain values, mutable so a form can bind to them. The defaults are
   the page's worked example.
2. **Checks.** `Check()` returns the problems before any engine sees the settings. Every rule an engine would reject is
   caught here first, plus a few limits against typing errors, which a front end may leave out.
3. **Options.** `ToOptions()` turns the settings into the engine's own options record.
4. **Runner.** `…Runner.RunAsync` calculates. With fixed rates it is one path with the plain calculator. With a range
   it is the three scenarios in full, then, when the settings include them, the random runs one at a time.
5. **Report.** The headline figures, the scenario paths, and with random runs an example run and percentile bands.

## Types

| Type | What it is |
|---|---|
| `CompoundInterestSettings`, `MortgageSettings`, `PensionSettings`, `LoanSettings`, `PlanSettings` | One engine's settings each (`EngineKind`); they implement `IEngineSettings`, with a name, the inflation setting it uses and its currency, and all but the loan `ITaxedSettings`, which names its tax setting and carries a copy of its rules. |
| `GeneralSettings` | What every calculation shares, edited on the Settings page: the start year, the random futures (with a number of its own for the plan) and the history the rates are suggested from. `ApplyTo` copies them, with an engine's inflation setting and tax setting, into its settings (see [Shared settings and lists](#shared-settings-and-lists)). |
| `InflationSetting` | How prices rise and how the rates move with them, under a name: a range of inflation and the movement of the random futures. |
| `TaxSetting` | Tax rules under a name, with the figures they're based on and whether they were changed since (see [Tax settings](#tax-settings)). |
| `TaxChoice` | The figures tax rules are based on: a country's figures of a year, or its newest; or blank. |
| `HistoryChoice` | The history the rates are suggested from: a country and a span of years (see [Rate suggestions](#rate-suggestions)). |
| `RateSuggestions`, `RateSuggestion` | What history suggests for a page's rates, rounded to a tenth of a point, and for the movement of the random futures. |
| `TaxFigures` | Every choice of figures a tax setting can be based on: picking them, bringing unchanged rules in line with them, and undoing changes. |
| `SettingsNames` | The names a settings file gives what it makes, in English or the visitor's language, and how names are compared. |
| `TaxRulesChecks` | The checks on tax rules as plain values, at the path of every value. |
| `CashSetting`, `TaxpayerSetting`, `CashFlowSetting`, `RealTargetSetting`, `MomentSetting`, `AccountSetting` (`PotSetting`, `LoanAccountSetting`, `DebtSetting`, `PensionAccountSetting`), `HomeSetting`, `MortgageSetting`, `MilestoneSetting` (`GoalSetting`, `PurchaseSetting`), `RuleSetting` (`SaveSetting`, `ContributeSetting`) | What a plan holds (see [The plan](#the-plan)). |
| `PlanMapping` | A plan's engine options, with the engine object of every account and milestone by id. |
| `RateSetting` | A rate as a page edits it (below). |
| `GrowthSetting` | How an amount changes each year: it stays the same, rises with prices, or a custom increase plus a share of inflation. Becomes an `Indexation`. |
| `ScenarioSettings` | The random runs: whether to take them at all (off unless set), how many ("futures to try", 1,000 unless set, and at least 100), the seed (42) and how the rates move. |
| `IncomeSetting` | An income for the taxes: an amount, its growth, and the calendar years it is earned in. |
| `SettingsIssue`, `IssueKind` | A problem with one setting: its path, the rule it breaks, and the rule's limit. |
| `InvalidSettingsException` | Thrown when settings with problems are calculated. |
| `CompoundInterestRunner`, `MortgageRunner`, `PensionRunner`, `LoanRunner`, `PlanRunner` | Calculate one page's settings. |
| `RunnerOptions`, `RunProgress<TReport>` | How a calculation shares the thread, whether it keeps to the limits against typing errors and which bands it measures besides the standard ones, and how far it is. |
| `RunEstimate`, `EstimateTier` | How long a calculation will take, and which notice goes with it. |
| `ScenarioReport<TResult>`, `Figure<TResult>`, `Percentiles`, `AmountPercentiles` | What a calculation gives, for any engine. |
| `Band`, `BandEdges` | A band of the random runs, the middle share of them, such as 95 % from P2.5 to P97.5, with the runs it needs; and its two edges in a report (see [Bands](#bands)). |
| `CompoundInterestReport`, `MortgageReport`, `PensionReport`, `LoanReport`, `PlanReport` | One page's report: its figures and headline values. |
| `MilestoneOutcome` | How likely a plan's milestone is, and when it comes. |
| `ISettings`, `RunnerJson` | What the browser keeps, and settings as JSON, versioned. |
| `SettingsFile`, `EngineLists` | Everything a visitor set, as a file or a link: the shared settings, the two lists of settings and a list of engines per kind (see [Settings files](#settings-files)). |
| `SettingsItem`, `SettingsPart` | One item of a file, the shared settings or an item of a list by its name, as an export or an import picks it; and the parts a page lists them under. |
| `SettingsImport`, `ImportProblem`, `ItemProblem`, `ItemComparison` | What reading a file or a link gave, why an item can't be imported, and what importing an item would do here. |
| `SettingsRun` | One combination of an engine, a tax setting and an inflation setting of a file, ready to check and calculate (see [Runs](#runs)). |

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
- **The tax rules are values.** An engine that can pay taxes holds a copy of its tax setting's rules as `TaxRules`, a
  `TaxSystemData` (see [data.md](data.md)): the newest Dutch figures unless set, built into the engine's `TaxSystem`
  when it calculates. The plan builds that system once, for both taxpayers, as the engine checks that a fiscal partner
  is taxed under the same system.
- **The currency is the engine's own** (`Currency`, `EUR` unless set, and the only one so far), so a file can hold
  engines in different currencies once there are more.

## Shared settings and lists

Some settings are the same for every calculation, and others describe the world a calculation assumes, which a visitor
may want to vary: what if prices rise faster, or the taxes are Belgian? So there are three kinds:

- **The shared settings** (`GeneralSettings`), one of each, edited on the Settings page: the start year, whether there
  are random futures, how many (with a number of its own for the plan) and their seed, and the history the rates are
  suggested from.
- **Inflation settings** (`InflationSetting`), under a name such as *Dutch history*: a range of inflation per year and
  how the rates move in the random futures (`Movement`, with its `Correlation` and `Persistence`). The movement sits
  here rather than with the random futures, because it describes the economy, not the calculation, and comes from the
  same history as the range. Its persistence moves the interest rates too, as the engine has one persistence for every
  rate.
- **Tax settings** (`TaxSetting`), under a name such as *Netherlands (newest)*: tax rules and the figures they're based
  on (see [Tax settings](#tax-settings)).

A settings file holds a list of inflation settings and a list of tax settings, and every engine names the one of each it
uses (`InflationSetting`, and `TaxSetting` for an engine that can pay taxes). So one setting serves many engines, a
change to it reaches all of them, and the console app can run one engine under each of them (see [Runs](#runs)). Before
an engine checks or calculates, `ApplyTo(engine, inflation, tax)` copies the shared settings and the two settings it
names into the engine's own settings; `SettingsFile.Apply(engine)` finds them by name.

- **Copies, not references.** Every engine keeps its own copy, so its settings stay a whole description of the
  calculation: the runners, the estimate and the reports work as before, and a report's snapshot tells when a change on
  the Settings page put its results out of date. Changing a setting afterwards doesn't reach an engine until it applies
  them again. A settings file writes them once, as every engine takes them over again when it opens (see
  [Settings files](#settings-files)).
- **The loan** only uses inflation for amounts in today's money, so it takes the expected rate, fixed, and keeps a
  single outcome. It has no taxes, so it names no tax setting.
- **The plan** takes `PlanRuns` random futures (200 unless set) instead of a calculator's 1,000, as a plan month costs
  as much as several engine periods.
- **Inflation** is what the Dutch history of every year suggests unless set, 0.2–4.4 % now, worked out from the data as
  the tax rules are, so it moves on when the site gets newer figures. The movement is the default one, as the euro
  countries' history suggests (see [Rate suggestions](#rate-suggestions)).
- **The history** (`History`) isn't copied: it only feeds the suggestions a page shows next to its rates, so no
  calculation changes with it. Nor is the currency, which is the engine's own.
- **The tax rules** go to every engine that can pay taxes, also one that is untaxed for now, so switching its taxes on
  uses them. Whether an engine pays taxes stays its own switch.
- **Names** (`SettingsNames`). A file names what it makes: an engine after its page, an inflation setting after where
  its figures come from, a tax setting after the figures it's based on (*Netherlands (newest)*, *Germany 2025*, *Blank
  rules*). The Runner and the console app name them in English (`SettingsNames.English`), and the website in the
  visitor's language. Names are compared without regard to case or the spaces around them (`Same`), are at most 60
  characters, and can't be `all`, which the command line uses for every one. They're unique per list, and an engine's
  across every kind, so a command can name one without its kind.
- **`Check()`.** `GeneralSettings.Check()` covers the start year, the random futures (and the plan's number of them when
  they're on) and the history: a defined country with a history (`NotDefined`, `UnknownReference`), years within its
  inflation series, and a span of at least two years (`MustBeAtLeast` at `History.ToYear`). `InflationSetting.Check()`
  covers the range and the movement, `TaxSetting.Check()` the figures (a defined kind; a country with figures and a year
  from its first figures) and every value of the rules. A name is checked by the file, which knows the others
  (`SettingsFile.CheckName`).

## Rate suggestions

`RateSuggestions` says what history suggests for a page's rates (see [rates.md](rates.md)), from the country and span
of years in `GeneralSettings.History` (the Netherlands over all its years unless set). A page shows the suggestion next
to the rate and offers to use it; nothing changes by itself.

| Member | For | Kind of rate |
|---|---|---|
| `Inflation(history)` | an inflation setting's inflation | `Inflation` |
| `Savings(history)` | a savings pot's return | `Savings` |
| `ConsumerCredit(history)` | a loan's rate | `ConsumerCredit` |
| `MortgageFollowUp(history, fixedRatePeriodInMonths, convention)` | a mortgage's follow-up rate | by the fixed-rate period (`MortgageKind`): up to 12 months variable, up to 60 the 1–5 years, up to 120 the 5–10 years, above that over 10 years; none without a fixed-rate period |
| `For(history, kind, convention)` | any kind | the kind given |
| `Movement(history)` | an inflation setting's custom movement of the random futures | every interest rate of the country together, rounded to 0.05 |

- **A `RateSuggestion`** holds the range of the summary's `SuggestedRange` rounded to a tenth of a point (`Minimum`,
  `Maximum`, and `ToSetting()` for a new `RateSetting`), the average, the years it covers, and the country whose figures
  they are.
- **Too few years.** A country with fewer than ten years of a rate in the span (`FewestYears`), or none, gets the euro
  area's figures when the euro area has more years in the same span: Dutch consumer credit, Irish savings, Croatia and
  Bulgaria. A span the visitor chose short keeps the country's own figures, when it has at least two years.
- **Nominal rates.** The history holds effective rates; a mortgage quoted nominally (annual / 12) gets the nominal rate
  that compounds to the same, 3.93 % for 4 % effective. Inflation is always effective.
- **The movement** is the country's own pooled estimate (`MovementEstimate.Pooled`); a country without interest rates
  gets the euro area's. The default movement (`MovementKind.Default`, Core's `RateMovement.Default`) is the same
  estimate over every country together.
- **Nothing to suggest** gives `null`: a history with problems, a rate with fewer than two years in the span, a
  mortgage without a follow-up rate.

## Tax settings

A `TaxSetting` holds tax rules under a name: the figures they're based on (`BasedOn`, a `TaxChoice`: a country's figures
of a year or its newest, or blank rules to fill in from scratch), the rules themselves (`Rules`), and whether they were
changed since (`Changed`, which a page sets on every edit). `TaxFigures` lists every choice of figures (`Choices`: each
country with figures, newest first, then blank) and works with them. The countries' figures always come from the
program itself (`InterestEngine.Data`), so a correction or a newer year reaches everyone. The rules are kept as values
too, so a settings file runs the rules it was written with.

- **`Pick(setting, choice)`** takes the figures' rules, unchanged. `RulesOf(choice)` gives a copy of them every time.
- **`Refresh(setting)`**, when the site starts, brings rules that weren't changed in line with their figures, so the
  newest figures move on with the site; changed rules stay as they are. When the figures are gone, the rules stay too,
  as changed ones. `FollowsFigures(setting)` says whether they still follow.
- **`Revert(setting)`** undoes the changes.
- **One list instead of presets.** Version 1 had one set of rules in use, picked from the countries' figures or from a
  preset of one's own saved under a name. A tax setting is both: copying one keeps its rules under a new name, as saving
  a preset did, and an engine picks one by name. So there are no presets any more, and a file of version 1 makes each of
  them a tax setting (see [Reading](#reading)).
- **A name follows the figures** when it's the one the figures give (`SettingsNames.Tax`), with a number or not: picking
  other figures (`SettingsFile.PickFigures`) renames *Netherlands (newest)* to *Germany (newest)*. A name of one's own,
  such as *My rules*, stays.

## Checks

`Check()` reports each problem as a `SettingsIssue`: the path of the setting (`Years`, `Return` for a whole rate,
`ContributionGrowth.InflationLinkage`, `Scenarios.Runs`, `AdditionalParts[0].Principal`), the rule (`IssueKind`) and its
limit. It holds no texts. The web app turns an issue into a message in the visitor's language, so a new language needs
no change here.

- **Every rule of an engine** is caught first: a rate at or below −100 %, a range upside down, a term of no periods, a
  fixed-payment loan without a payment, additional mortgage parts that borrow more than the whole mortgage, negative
  incomes, an undefined choice, and so on. The tests pair every such check with the engine (or its options) rejecting
  the same settings.
- **The tax rules** of a taxed page are checked value by value (`TaxRulesChecks`), with paths such as
  `TaxRules.IncomeTax[0].Brackets[1].Rate`: lists, rules and brackets that are missing (`Required`), brackets that
  don't start at 0 (`MustStartAtZero`) or don't rise (`MustRise`), rates and amounts out of range, years that end before
  they start, timelines that overlap (`Overlaps`), a capital tax with a setting its base doesn't use (`NotUsedByBase`),
  the deduction formula and the indexation. The tests pair every one with `TaxSystemData.ToTaxSystem()` rejecting the
  same rules. An untaxed page doesn't check them.
- **Enough runs for the bands.** Every band needs ten runs beyond each of its edges (see [Bands](#bands)), so with
  random runs on, `Scenarios.Runs` must be at least what the widest band needs: 100 for the standard bands, more for the
  bands a front end asks for (`Check(limits, bands)`). The issue is `TooFewRunsForBands`, with that number as its
  limit. It's a rule of the statistics, not a limit against typing errors, so it stays when the limits are off. The
  Settings page's numbers, the futures to try and the plan's own (`PlanRuns`), are checked for the standard bands.
- **A few limits against typing errors** go further than the engines:
  - rates at most 100 % a year;
  - at most 100 years (a mortgage or a loan part at most 50);
  - at most 100,000 random runs;
  - calendar years from 1900 to 2200 (`SettingsLimits`).

  They are the website's, there to catch a typing error before a calculation starts; the engines have no such limits.
  So they are optional: `Check(limits: false)` leaves exactly them out and keeps every rule of the engines (a calendar
  year then only has to be at least 1), and `RunnerOptions.CheckLimits`, on unless a front end turns it off, decides
  which check `RunAsync` makes. The website keeps them. The console app turns them off and warns about a long
  calculation instead, with the time and the memory it will take (see [console.md](console.md#while-it-runs)).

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
| `MeasuredBands` | The bands its percentiles have, from the narrowest: the standard ones and those the options asked for. |
| `Bands(figure)`, `AtEnd(figure)` | The percentiles of a figure at every recorded period, and at the last one. |
| `Yearly(path, period)` | A path summarized per year (`Summarize` on every 12 months), for a yearly table. |

A `Figure` picks an `Amount` from a result. Its bands are `AmountPercentiles`: a `Percentiles` nominal and one real,
each with the median and the edges of every band measured, as `Distribution.Percentile` works them out (Excel's
`PERCENTILE.INC`). The standard bands are always there: 50 %, P25 to P75, which a page calls the *likely range*, and
80 %, P10 to P90, the *wide range*; the median is *most likely*. A front end asks for more with `RunnerOptions.Bands`
(see [Bands](#bands)). `percentiles[band]` gives a band's `BandEdges` (`Low` and `High`), and `P10`, `P25`, `P75` and
`P90` the standard ones' edges. With fixed rates every percentile is the path's value. Without random runs every one is
the average scenario's value, so the headline values are the *expected* case, and a page takes the range from the
minimum and maximum scenarios: the *worst* and the *best case*.

Each engine's report records its own figures and adds the headline values a page writes its summary sentence from:

| Report | Figures | Headline values |
|---|---|---|
| `CompoundInterestReport` | balance, interest, contributions | final balance, interest earned, total contributions |
| `MortgageReport` | payment, debt, home value, equity (*overwaarde*), interest, tax benefit | first payment; the first year's net monthly cost; the payment after the fixed-rate period (*rentevaste periode*); total interest; total tax benefit; final equity |
| `PensionReport` | pension pot, the alternative, the advantage, net payouts | pot at retirement, first payout before and after tax, final advantage, total tax refunds |
| `LoanReport` | debt, interest, payments | first payment, total interest (the cost of the credit), total paid, the period it is paid off |
| `PlanReport` | net worth | final net worth, each milestone's chance and month, total taxes (see [The plan](#the-plan)) |

## Bands

A band is the middle share of the random runs: 95 % leaves 2.5 % of them below it and 2.5 % above, so it runs from the
2.5th to the 97.5th percentile. It's the probabilistically symmetric coverage interval of the supplement on Monte Carlo
methods to the Guide to the expression of uncertainty in measurement (JCGM 101:2008), the one a fan chart draws too:
the same share is left out on either side, so every band holds the narrower ones and the median sits inside them all.
A band describes how far the outcomes spread under the ranges a visitor gave, not how sure those ranges are, so it
isn't a confidence interval.

- **Ten runs beyond each edge.** A percentile near the edge of the runs rests on the few runs beyond it; with too few
  it's hardly more than the most extreme run. So a band needs at least ten runs beyond each of its edges: a band that
  leaves *p* % outside needs 2,000 / *p* runs, rounded up (`RunsNeeded`). 50 % needs 40, 80 % 100, 95 % 400, 99 % 2,000
  and 99.9 % 20,000. Ten keeps an edge from being a guess; more runs still make it steadier.
- **At least 100 runs.** The standard bands are always measured, and the wide range needs 100, so that's the fewest
  random runs any calculation takes (`FewestRuns`), whatever bands it asks for.
- **Any share above 0 % and below 100 %**, in steps of 0.1 % (`Band.Of(95m)`), so P2.5 and P0.05 are edges but a
  percentile with three decimals isn't. `Band.Fan` is six bands at once, 50, 80, 90, 95, 98 and 99 %, for a fan chart,
  and needs 2,000 runs.
- **A run option, not a setting** (`RunnerOptions.Bands`). Bands change what a report measures, not what is
  calculated: the same settings and seed give the same runs whatever the bands. So they aren't in a settings file or
  remembered by the browser, and only the check of the runs depends on them.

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
  taxed under the plan's `TaxRules` from the start year, both under one system built from them. An untaxed plan has no
  taxation, and leaves out what only the taxes use: the tax rules, the taxpayers and the asset classes aren't checked. Who holds a pension only matters for the taxes, so in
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
- what needs the taxes (`RequiresTaxes`) or a fiscal partner (`RequiresPartner`) has them, and a contribution without
  an amount, which pays the most that can be deducted, has tax rules with a limit on pension deductions (*jaarruimte*,
  `RequiresDeductionLimit`), as without one every contribution is deducted whole and there's no most to pay;
- the tax rules can tax the household's holdings, as the plan does: in a year with a debt rule at most one rule on
  holdings per asset class (`Overlaps`) and the rules of the classes alike but for their deemed return
  (`RulesDisagree`), as debts count against capital taxed as one; and in any year at most one tax that carries losses
  forward. Reported at the later rule of a pair.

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
  (`MilestoneOutcome`), with the same bands as net worth. The month's percentiles are over the runs that reach it
  only, so with a share of 40 % they rest on 40 % of the runs. Without random runs the share is 1 or 0, and the month the average scenario's (with fixed rates
  the one path's).
- `TotalTaxes`: every run's taxes added up first, refunds counted, and then the percentiles. They describe whole runs,
  which adding up the months' percentiles wouldn't. Without random runs, the average scenario's total.
- `MonthReached(path, id)`: the month a path reaches a milestone in, so a page can say when the worst and the best case
  reach it.
- `FinalNetWorth`, the bands of net worth (`NetWorth`), and the mapping, to find the accounts in the scenario paths and
  the example run.

A provisional report covers the runs done so far, its milestones and taxes included.

## JSON

`RunnerJson.Serialize` and `Deserialize` write and read settings as JSON: an engine's settings, the `GeneralSettings`,
an `InflationSetting` and a `TaxSetting`, all of them `ISettings`. That is what the browser remembers, and what a
settings file is made of (see [Settings files](#settings-files)).

- **What's in it:** property names in camelCase, choices by name, and the format's `Version` (`CurrentVersion`, now 2).
  Version 2 brought the lists: an engine names its inflation setting and tax setting and has a currency of its own, and
  the shared settings lost what moved there. A later version is refused with `NotSupportedException`, and a setting
  missing from the JSON keeps its default. The tax rules are written as the files of `InterestEngine.Data` write them.
- **What's left out:** worked-out values, such as a rate's expected value.
- **How it's built:** the JSON code is generated at compile time (`RunnerJsonContext`), and the project is marked
  `IsAotCompatible`, because the web app runs it compiled ahead of time in WebAssembly, where reflection is out.

## Settings files

`SettingsFile` holds everything a visitor set, to keep, to take to another device, or to run in the console app: the
shared settings (`General`), the lists of inflation settings and tax settings (`InflationSettings`, `TaxSettings`), and
the engines, a list per kind (`Engines`, an `EngineLists`). Every item of a list has a name, and every item is exported
and imported on its own (`SettingsItem`: the shared settings, or an item of a list by its part and name), so a file can
hold some of them and an import can take some of what a file holds. The parts (`SettingsPart`: `General`,
`InflationSettings`, `TaxSettings`, and one per kind of engine) group the items for a page to list. `Examples(names)` is
what a new visitor has: the default shared settings, one inflation setting and one tax setting, and one engine of every
kind, each its page's example, named after its page.

Results aren't in it: a page or the console app calculates them again. The random futures take the same seed
(`GeneralSettings.Seed`), so they come out the same, unless the program changed in between.

### Editing the lists

A page edits the lists through the file, so the names an engine refers to stay whole:

- **Adding.** `AddEngine(kind)` adds the page's example, `AddInflationSetting()` the defaults and
  `AddTaxSetting(choice)` the rules of the figures given, each at the end of its list. A new engine takes the first
  inflation setting and, when it can pay taxes, the first tax setting, so the first of a list is the default.
- **Names.** A new item gets the name `SettingsNames` gives it, or, when that's taken, that name with the lowest free
  number from 2 (`NextName`: *Mortgage 2*; a number below 1,000 it ends in is dropped first, so a year stays).
  `CheckName(part, name, except)` reports a missing name, one over 60 characters, `all`, or one that's taken.
- **`Copy(item)`** copies an item under the next free name; a copy of an engine names the same settings.
- **`Rename(item, name)`** renames; renaming a setting follows into every engine that uses it.
- **`Remove(item)`** removes; the engines that used a removed setting move to the first of its list. The last of a
  list, and the last engine of a kind, can't be removed, so there's always a setting to move to and an engine for a page
  to show.
- **`PickFigures(name, choice)`** picks figures for a tax setting, with its name when that follows the figures (see
  [Tax settings](#tax-settings)), and the engines that use it take the new rules.

### The file and the link

`ToJson()` writes the file as indented JSON:

```json
{
  "format": "interestengine.settings",
  "version": 2,
  "exportedOn": "2026-12-14",
  "general": { "version": 2, "startYear": 2026, "includeRandomRuns": false, "runs": 1000, "seed": 42, "planRuns": 200, "history": { … } },
  "inflationSettings": [
    { "version": 2, "name": "Dutch history", "inflation": { "minimum": 0.002, "maximum": 0.044 }, "movement": "Default", … }
  ],
  "taxSettings": [
    { "version": 2, "name": "Netherlands (newest)", "basedOn": { "kind": "Country", "country": "Netherlands", "year": null }, "changed": false, "rules": { … } }
  ],
  "engines": {
    "compoundInterest": [ { "engine": "CompoundInterest", "version": 2, "name": "Compound interest", "inflationSetting": "Dutch history", "taxSetting": "Netherlands (newest)", … } ],
    "mortgage": [ … ], "pension": [ … ], "loan": [ … ], "plan": [ … ]
  }
}
```

- **A marker and a version.** `format` (`SettingsFile.Format`) tells a settings file from other JSON, such as one
  engine's remembered settings. `version` is `RunnerJson.CurrentVersion`, and every item carries its own as well, since
  an item is the JSON the browser remembers. It only needs to go up when an older program would misread a newer file: a
  setting missing from an item keeps its default, and a part the program doesn't know is passed over.
- **Everything once.** An engine leaves out what it takes from its settings: the start year, inflation, the random
  futures with their movement, and the tax rules, the properties `ApplyTo` sets. Without that, the tax rules would be in
  the file once per engine. Its name, the names of its settings and its currency are its own, so they're written.
- **Tax rules are written whole.** Version 1 named rules the site could rebuild, such as unchanged rules of a country's
  figures, and left them out. A file of version 2 writes every tax setting with its rules, so it runs the rules it was
  written with on any version that reads it, and the console app needs nothing but the file. The rules of a country
  take about 13 KB of the 25 KB of the examples.
- **The link.** `ToLinkData()` gives what a link carries after `#settings=`: the same JSON, written compactly,
  compressed with Deflate and in base64url, so it can stand in an address as it is. The examples take about 3,000
  characters, and each tax setting adds about 1,200, as a country's rules compress well. `ReadLinkData(data)` reads it
  back as `Read` reads a file.
- **`Only(items)`** gives a copy with the chosen items and the settings their engines use, so it runs on its own: what
  an export writes. `Only(parts)` takes every item of the chosen parts.

### Reading

`Read(json, names)` reads a file item by item into a `SettingsImport`: the items that could be read (`File`), and why
the others can't be imported (`Problems`, an `ItemProblem` per item, with its part, name and place in its list). Nothing
is imported yet. Every item is read on its own, so a damaged item, or one of a later version, doesn't keep the others
from being imported.

- **The whole file** can't be imported (`Problem`) when it's longer than `MaximumLength`, 5 MB (`TooLarge`), isn't JSON
  with the marker (`NotSettings`), or has a later version (`LaterVersion`). A link that isn't base64url or doesn't unpack
  isn't settings either, and one that unpacks to more than 5 MB is too large: a few kilobytes can unpack to gigabytes.
- **An item** has a later version (`LaterVersion`) or is damaged (`Damaged`): no name, an engine of another kind than
  its list (by the `engine` it names), a value of the wrong kind, or nothing (`null`) where a value is needed. A list
  that isn't a list is one problem. A file is read more strictly than what the browser remembers
  (`RespectNullableAnnotations`), and an item's checks have to be able to run, so what a page couldn't show is caught
  here. A name that breaks a rule, such as one an item before it already has, is read as it is, and `Check()` reports it
  (see [Checking the file](#checking-the-file)).
- **A file edited by hand** may hold comments, trailing commas and an item's `kind` anywhere in it. Values that break a
  rule, such as a negative term, are read as they are: a page shows them as it does anything typed in, and the console
  app reports them before it runs.
- **Version 1 still reads.** A file that held one of everything is converted: each page becomes an engine named after
  its page, the shared inflation and movement an inflation setting, and the rules in use and every preset of one's own a
  tax setting. An engine from a file that held only pages names no settings, as it took the shared settings of the
  device it was imported on: it takes the first of each list there.

### Comparing and importing

- **`CompareWith(here)`** says per item what importing it would do to what this device has (`here`), as an
  `ItemComparison`: whether the file holds the example (`HoldsExample`: the defaults of its kind, whatever its name and
  the settings it names), is the same as here (`SameAsHere`), would replace an item of one's own (`ReplacesOwn`), or is
  new here (`IsNew`). An item of a list meets the one here with the same name. Items are compared as the file writes
  them, so what an engine takes from its settings makes no difference.
- **`ImportInto(here, items)`** gives what this device has after importing the chosen items, as a new `SettingsFile`
  that shares nothing with the file or with `here`. `here` stays as it is, so a page can put it back.
  - The shared settings replace those here.
  - An item of a list replaces the one here with the same name, where it is, or is added at the end of its list. A
    chosen engine brings the inflation and tax settings it uses, so it runs as it did where it was exported.
  - A tax setting whose rules differ from what its figures give now counts as changed, so it keeps the file's rules
    rather than following the figures of this program.
  - Every engine then takes its settings as they are after the import. An item not chosen, or not in the file, stays as
    it is.

### Checking the file

`Check()` checks the file as a whole: the shared settings, the names of every item (needed, at most 60 characters, not
`all`, and not one an item before it has: `Required`, `MustBeAtMost`, `Reserved`, `Duplicate`), every inflation and tax
setting, and the settings each engine names. A taxed engine needs a tax setting the file has, and every engine an
inflation setting, as every engine uses inflation (the loan its middle). An untaxed engine may name none, or one the
file doesn't have: what isn't used isn't checked. A missing name reads as none, never as the standard name, because
standard names differ by language and a guess could pick the wrong setting. Every issue is at its place in the file
(`PathOf`), such as `engines.mortgage[0].taxSetting`. The engines' own values are checked per run.

### Runs

`Runs(engines, taxSettings, inflationSettings)` gives every combination of the engines, tax settings and inflation
settings named: engine by engine, then tax setting by tax setting, then inflation setting by inflation setting. It's how
the console app runs a file (see [console.md](console.md#runs-from-a-settings-file)).

- **Names or every one.** `null` for the engines is every engine, and `null` for a list is each engine's own setting.
  `all` (`SettingsNames.All`) among the names stands for every one of the list. A name the file doesn't have throws an
  `ArgumentException`.
- **The count is always engines × tax settings × inflation settings**, also for an engine that can't pay taxes, which
  runs once for every tax setting too. That keeps the count easy to predict; the console app says when runs come out the
  same.
- **A `SettingsRun`** holds the engine's name, its place in the file for issues to name (`engines.mortgage[1]`), a copy
  of its settings that has taken the run's settings (`Resolve`), and the names of the run's tax and inflation settings.

## Left out

- Messages for the issues: the web app writes them, in English and Dutch.
- How steady a band's edges are: a confidence interval on a percentile itself, from the order statistics or by
  bootstrapping. Ten runs beyond each edge keeps an edge from being a guess, and more runs make it steadier.
- A check that a milestone's months have ten runs beyond each edge of every band: they're over the runs that reach it,
  which may be fewer than the band needs. The share says how many there are.
- Bands per account in the plan. Of every run it keeps net worth, the milestones and the taxes, so a page shows an
  account's own figures for the scenarios and the example run only.
- Paying off a debt faster than its repayment: the engine's `Save` into a pot below zero wouldn't stop at zero. A loan
  or debt taken out during the plan isn't covered either, as no milestone borrows.
- Spreading the runs over Web Workers. The runs don't depend on each other, so they could be split without changing a
  number.
- Merging a plan from a settings file into the plan here: an engine replaces the one with the same name as a whole.
- Running combinations on the website. `SettingsFile.Runs` is in the Runner, so a page can follow.
- An inflation setting per currency, and converting between currencies.
- Reordering a list: the first stays the default for new engines.
- Picking items by position or by pattern (`Mortgage*`).
- A memory limit. Every recorded value is kept, as a `decimal` nominal and real, for every run. A monthly calculation
  of ten years records 120 months, so 100,000 runs of a ten-year mortgage (six figures) keep about 2 GB. The website's
  estimate shows the red notice for that, and the console app warns with the memory it needs, but nothing stops it.

## Where to look in the code

`src/InterestEngine.Runner/`:

| Location | What's there |
|---|---|
| `Settings/` | The settings classes and `EngineKind`, `GeneralSettings`, `InflationSetting`, `SettingsNames`, `RateSetting`, `GrowthSetting`, `ScenarioSettings`, `IncomeSetting`, the issues, `RunnerJson`, and `Checks.cs` with the rules every settings class uses. |
| `Settings/Rates/` | `HistoryChoice`, `RateSuggestions` and `RateSuggestion`, and `HistoryDefaults` (the Dutch inflation every page starts with). |
| `Settings/Taxes/` | `TaxSetting`, `TaxChoice`, `TaxFigures`, `TaxRulesChecks`, and `TaxDefaults` (the newest Dutch rules every page starts with). |
| `Settings/Files/` | `SettingsFile` (the lists and editing them, writing the file and the link, reading them item by item, comparing and importing, the checks and the runs), `EngineLists`, `SettingsItem`, `SettingsPart`, `SettingsImport`, `ImportProblem`, `ItemProblem`, `ItemComparison`, `SettingsRun`, and `Version1.cs` (what a file of version 1 held, only to read it). |
| `Settings/Plan/` | The plan's settings: `PlanSettings.cs` (the values, the example, ranges and periods), `PlanSettings.Mapping.cs` (`Map`), `PlanSettings.Checks.cs` (`Check`), `PlanSettings.Editing.cs` (`UsesOf`, `Remove`, `NextId`), the items (`PlanItems.cs`, `PlanAccounts.cs`, `PlanHomes.cs`, `PlanMilestones.cs`, `PlanRules.cs`) and `PlanMapping`. |
| `Running/ScenarioRunner.cs`, `Running/RunnerOptions.cs` | The calculation for every engine: the check it makes first, the copy, the scenarios, the runs one at a time, the recorded figures, the hook through which a report keeps more of every run, progress, yielding and cancelling; and the options a front end sets for it. |
| `Running/Runners.cs` | Each engine's runner: its calculators, starting amount, period and report. |
| `Running/PlanRunner.cs` | The plan's runner, and `PlanRun`: the mapping of the copy, and the milestones and taxes it keeps of every run. |
| `Running/RunEstimate.cs` | The estimate and its tiers. |
| `Reports/` | `ScenarioReport`, the figures and percentiles (`Percentiles.cs`), the bands and the runs each needs (`Band.cs`), and each page's report. |
| `tests/InterestEngine.Runner.Tests` | Per settings class the defaults, the options, the checks and the engine rules they catch, with and without the limits against typing errors, and the limits themselves (`SettingsLimitsTests`); per runner the paths, the scenarios alone without random runs, the library's runs and bands, and the headline values; progress, provisional reports and cancelling; the estimate and the device factor; JSON round trips. The bands (`BandTests`: their edges, the runs each needs and the shares refused; `PercentilesTests`; `BandsRunnerTests`: every engine and the plan with a band asked for, and the check of the runs). For the plan (`Plan…Tests`) also the mapping of every item and moment, the editing, and the milestones and taxes over the runs; `TestSupport/PlanSamples.cs` holds its plans. The shared settings and their copies (`GeneralSettingsTests`), the inflation and tax settings (`InflationSettingTests`, `TaxSettingTests`), the figures (`TaxFiguresTests`), the names (`SettingsNamesTests`), the engine lists (`EngineListsTests`), every tax rules check paired with the rules being rejected (`TaxRulesChecksTests`), the suggestions of every country and kind (`RateSuggestionsTests`), and the settings files (`SettingsFile…Tests`): writing, reading item by item, links, editing the lists, comparing and importing, the checks, the runs, and files of version 1 (`SettingsFileVersion1Tests`, with `Version1/`), with every item changed from its example in `TestSupport/SettingsFiles.cs`. |
