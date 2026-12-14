# InterestEngine

InterestEngine is a C# (.NET 10) library that calculates personal finances over time, the Dutch way: savings and
investments, loans, mortgages, a private pension (lijfrente), the income tax and taxes on capital, and a household
**plan** that combines all of them month by month. The taxes are Dutch unless chosen otherwise, with ready-made tax
systems for every country that uses the euro and for the EU's own staff, year by year, and the history of inflation and
interest rates in those countries to base the rates on. `InterestEngine.Web` is a static
website on top of it that runs every calculation in the visitor's own browser, and `InterestEngine.ConsoleApp` a
command-line program, `interestengine`, that runs the same calculations in a terminal and writes them to CSV files; both
stand on `InterestEngine.Runner`.

Everything is calculated in `decimal`, period by period, in **nominal** money (euros of the moment) and in **real**
money (purchasing power at the start), and every calculation can run under uncertain rates as four **scenarios**
plus any number of **random runs**.

## Reading these docs

Read this page first, then the page of the project you work on. The pages explain what each part does and why; the
XML documentation comments (`///`) on every public member are the reference for details, and the code is the last
stop. The pages name the files to open when you do need the code.

The repository has three pages of its own, outside `docs/`: [README.md](../README.md) introduces the project to
someone who has just found it, [DATA-SOURCES.md](../DATA-SOURCES.md) says where the figures in
`InterestEngine.Data` come from and what reusing them asks of you, and [LICENSE](../LICENSE) is the MIT license
the code is under.

| Page | What it covers |
|---|---|
| [architecture.md](architecture.md) | How the projects fit together: the engine contract, scenarios, engines built from other engines, statelessness, results, taxes. **Read second.** |
| [core.md](core.md) | `InterestEngine.Core`: the engine interfaces, results, rates and periods, rate selection, scenarios and random runs, the base class for engines. |
| [compound-interest.md](compound-interest.md) | `InterestEngine.CompoundInterest`: a pot of savings or investments with contributions and withdrawals. |
| [loan.md](loan.md) | `InterestEngine.Loan`: a loan with a term or a fixed payment, such as a personal loan or a revolving credit. |
| [mortgage.md](mortgage.md) | `InterestEngine.Mortgage`: a Dutch mortgage built from loans, with fixed-rate periods, the home value and the mortgage interest deduction. |
| [pension.md](pension.md) | `InterestEngine.Pension`: a lijfrente next to investing the same money elsewhere, with its tax treatment. |
| [tax.md](tax.md) | `InterestEngine.Tax`: tax systems over calendar years, box 1 with its social contributions and deductions, the own home, box 3 and the debts that lower it. |
| [data.md](data.md) | `InterestEngine.Data`: the ready-made tax systems, a JSON file per country with a version for every year of figures; the 21 euro countries and the EU's own staff, from their first euro year or as far back as their figures go, each compared with OECD or published examples. |
| [rates.md](rates.md) | `InterestEngine.Data.Rates`: the history of inflation and interest rates per country, year by year, from Eurostat and the ECB; statistics over a span of years with a range an engine can take, and an estimate of how interest rates move with inflation. |
| [plan.md](plan.md) | `InterestEngine.Plan`: a household plan that runs all engines together, with milestones, rules and joint taxes, for one taxpayer or two fiscal partners. |
| [runner.md](runner.md) | `InterestEngine.Runner`: what a front end, the website or the console app, needs between its settings and the engines, for the four engines and the plan: settings, the settings they share and the named inflation and tax settings they pick from, checks (with limits against typing errors that a front end may leave out), options, calculations that run the random runs one at a time, reports with the bands of the runs, and a time estimate; and everything as one settings file or link, with lists of named engines and settings, to take to another device or to run every combination of. |
| [web.md](web.md) | `InterestEngine.Web`: the static Blazor WebAssembly site: its pages, the plan builder, a picker of named engines on every page, the Settings page with its lists of prices and tax rules and the history the rates are suggested from, the Export page that takes everything, or any item of it, to another device as a file or a link, how a calculation runs in the browser, remembering, languages, themes and charts, and the home page's download of the console app; and how it is released, from CI to the server. |
| [console.md](console.md) | `InterestEngine.ConsoleApp`: the command-line program `interestengine`: its commands and where their settings start, the website's settings files and every combination of their engines, tax settings and inflation settings in one command (`from-settings`), a plan without taxes, writing values and lists, the files with every column and choosing which to write, the bands of the random futures, the summary, what happens while it runs, and how it is released as a native program per platform. |

## The solution

```
InterestEngine.slnx
├── src/
│   ├── InterestEngine.Core               engine contract, rates, scenarios, base engine      (no dependencies)
│   ├── InterestEngine.Tax                tax systems and tax calculations                     → Core
│   ├── InterestEngine.CompoundInterest   savings and investments                              → Core, Tax
│   ├── InterestEngine.Loan               loans                                                → Core
│   ├── InterestEngine.Mortgage           mortgages, built from loans                          → Core, Tax, Loan
│   ├── InterestEngine.Pension            lijfrente pensions                                   → Core, Tax
│   ├── InterestEngine.Plan               household plan combining the engines                 → all of the above
│   ├── InterestEngine.Data               ready-made tax systems and rate history, from JSON   → Core, Tax
│   ├── InterestEngine.Runner             settings, checks and runs for the front ends         → all of the above
│   ├── InterestEngine.Web                the website, Blazor WebAssembly                      → Runner
│   └── InterestEngine.ConsoleApp         the command line, interestengine                     → Runner
└── tests/
    └── InterestEngine.<Project>.Tests    one xUnit project per source project
```

Each engine project has the same shape: an `…Options` record (the configuration), a `…Calculator` (the engine for one
scenario), a `Scenario…Calculator` (the same engine run for all four scenarios), and a `…PeriodResult` record (the
outcome of one period).

## Concepts used everywhere

These words mean the same thing in every project.

- **Period.** A calculation runs period by period: a month or a year (`Period.Month`, `Period.Year`). Mortgages and
  plans are monthly, pensions yearly, a compound interest pot either. Periods are numbered from 1, and the **years of a
  calculation** are counted from its first period: months 1–12 are year 1, whatever the calendar says.
- **Rates are fractions.** `0.05m` is 5 %. Every public option takes **annual** rates; an engine converts them to rates
  per period. An annual rate is **effective** (twelve compounded months give exactly the annual rate, as savings rates
  are quoted) or **nominal** (annual / 12, as Dutch lenders charge mortgage interest). Inflation is always effective.
- **Fixed or a range.** A `Rate` is fixed (`Rate.Fixed(0.04m)`) or a range (`Rate.Range(0.02m, 0.06m)`). A calculator
  that follows one scenario accepts ranges only when it is given a rate selector; the `Scenario…Calculator` of every
  engine is the usual way to calculate ranges.
- **Scenarios.** For ranges there are four scenarios: `Minimum` (lowest interest, highest inflation), `Maximum` (the
  reverse), `Average` (midpoints) and `Random` (random values within the ranges, calculated once per **random run**,
  1,000 by default). Percentiles come from the random runs, not from `Minimum` and `Maximum`. A front end shows them as
  **bands**, the middle share of the runs: the likely range (50 %, P25 to P75) and the wide range (80 %, P10 to P90),
  or others it asks for, each with at least ten runs beyond its edges, so at least 100 runs (see
  [runner.md](runner.md#bands)).
- **Nominal and real.** Every money figure is an `Amount(Nominal, Real)`. The real value is the nominal one divided by
  the **price index** at the moment the money moves: money at the start of a period uses the index at its start,
  everything else the index at its end. Real values therefore don't add up exactly; the gap is purchasing power lost to
  inflation.
- **Currency.** Every engine calculates in one currency, the `Currency` on its options: `EUR` unless set, and the
  only one so far. Every amount it takes and returns is in it, and every result says which it is
  (`PeriodResult.Currency`), so an `Amount` carries no currency of its own. Engines built from engines hand their
  currency to the engines inside them.
- **Adjustments.** Deposits (positive) and withdrawals (negative) from outside: `simulation.Adjust(amount)` or a
  `PeriodInput` with `AdjustmentAtStart` / `AdjustmentAtEnd`. Money at the start of a period earns that period's
  interest; money at the end doesn't.
- **Indexation.** How an amount changes from year to year: multiplied at the start of every year after the first by
  (1 + annual increase) × (1 + linkage × the inflation of the year before). `Indexation.Inflation` keeps purchasing
  power, `Indexation.None` keeps the amount. The inflation is the one the calculation itself had, so every scenario and
  random run indexes its own way.
- **Calculation years and calendar years.** Taxes need calendar years: a `Taxation` names the calendar year of
  calculation year 1 (`StartYear`), and year *n* is `StartYear + n − 1`. Taxes are settled once a year, at the end of
  the year's last period.
- **Results.** Every period returns an immutable record derived from `PeriodResult`, with value equality. A result
  carries opening balance, adjustment, interest and closing balance (opening + adjustment + interest = closing), the
  rates and price index of the period, and running totals.
- **Summaries.** `results.Summarize()` turns the results of consecutive periods into one result of the same type, as one
  longer period: money that moves is summed, balances and running totals come from the first or the last period, and
  the rates are compounded over the whole span, not per year. It works for every engine, and for scenario results run
  by run, so a distribution over a summary is one over whole runs. `months.Chunk(12).Select(year => year.Summarize())`
  gives the years.
- **Validation.** Every calculator checks its options in its constructor and throws `ArgumentNullException`,
  `ArgumentOutOfRangeException` or `ArgumentException`, as the XML docs of each constructor list in full.

## A first example

```csharp
using InterestEngine.CompoundInterest;
using InterestEngine.Core;

// €10,000 now plus €200 a month at 2–8 % a year, with 1–3 % inflation, for 30 years.
var options = new CompoundInterestOptions
{
    Period = Period.Month,
    AnnualInterestRate = Rate.Range(0.02m, 0.08m),
    AnnualInflationRate = Rate.Range(0.01m, 0.03m),
    Contribution = 200m,
    ContributionInflationLinkage = 1m,      // the contribution keeps its purchasing power
};

var results = new ScenarioCompoundInterestCalculator(options, new SystemRandomSource(seed: 42))
    .CalculatePeriods(startingAmount: 10_000m, periods: 360);

var last = results[^1];
var median = last.RandomRuns.Distribution(result => result.ClosingBalance.Real).Median;
var worstCase = last.Minimum.ClosingBalance.Real;   // every month at 2 % with 3 % inflation

var whole = results.Summarize();                     // the 360 months as one result, run by run
var medianInterest = whole.RandomRuns.Distribution(result => result.Interest.Real).Median;
```

Every engine works the same way: build the options, pick a calculator, and call `CalculatePeriods`, `CalculateFinal`
or `StartSimulation` (step by step, with adjustments in between). A scenario calculator also has `CalculateRandomRuns`,
which gives the random runs one at a time instead of keeping them all; see [core.md](core.md). See [plan.md](plan.md)
for a household example.

## Working on the code

**Build and test** (the SDK version and the test runner, Microsoft.Testing.Platform, are pinned in `global.json`):

```bash
dotnet build InterestEngine.slnx
dotnet test --solution InterestEngine.slnx
dotnet test --project tests/InterestEngine.Plan.Tests
```

**Code conventions.**

- `Directory.Build.props` turns on nullable reference types and `TreatWarningsAsErrors`, and every source project
  generates its XML documentation, so **every public member needs an XML doc comment** and a missing one, or a broken
  `cref`, fails the build.
- CI restores, builds and publishes with `/warnaserror`, so NuGet's and MSBuild's warnings, and the trimming and AOT
  warnings of the publishes of the website and of the console app, compiled ahead of time, fail it as well;
  `dotnet build InterestEngine.slnx /warnaserror` shows locally what CI will say. Every change on `main` that passes CI
  is deployed (see [web.md](web.md#deploying)), and a pushed version tag releases the console app (see
  [console.md](console.md#releasing)).
- Package versions are managed centrally in `Directory.Packages.props`.
- Options and results are records with `init` properties. Collections in results that must compare by value have
  their own types (`RandomRuns<T>`, `MortgagePartResults`, `PlanAccountResults`, `ReachedMilestones`, `Brackets`).
- Calculators are stateless and immutable; the state of one calculation lives in its simulation (see
  [architecture.md](architecture.md)).
- Comments and XML docs explain *why*, in plain sentences, with the Dutch term in parentheses where there is one
  (*lijfrente*, *jaarruimte*, *eigenwoningforfait*).

**Tests.** xUnit v3 with Shouldly.

- Hand-checked values use round numbers: rates such as exactly 1 % a month (`1.01^12 − 1` effective) keep them
  exact.
- Long-running identities, such as opening + adjustment + interest = closing every period, are checked over generated
  grids (`Grid.Of`).
- *Oracles* (`CompoundInterestOracle`, `LoanOracle`, `MortgageOracle`, `PensionOracle`) recompute expected values
  independently.
- `ShouldBeApproximately(expected, scale)` compares decimals to 20 significant digits, and `StubRandomSource` makes
  random runs deterministic.
- Each test project's `TestSupport` folder holds its shorthands.

**How features are built.** Work is driven by GitHub issues on a branch named `<issue>-<name>`, in three gated phases:

1. Design, agreed before any code.
2. The new types with `NotImplementedException` stubs, and a test suite that fails on the new paths only.
3. The implementation, without changing the tests.

Once a feature is implemented, the pages in `docs/` that describe it are updated on the same branch.

## Not covered (yet)

One follow-up issue of the plan: selling a home; converting money between currencies, or between the money of
different years beyond the real values every result already has; and returns of shares, bonds and homes from the past,
next to the inflation and interest rates the history already holds. Tax rules and prices of one's own can already be
made on the website's Settings page, as many as one likes, from a country's figures or from scratch, and the console app
runs every combination of them at once.

Each page lists what its part leaves out.
