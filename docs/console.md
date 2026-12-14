# InterestEngine.ConsoleApp

The command line: a program called `interestengine` that runs the website's calculations in a terminal and writes every
month or year to CSV files, for a spreadsheet or a script of one's own, with a short summary on the screen. It stands
on `InterestEngine.Runner` next to the website (see [runner.md](runner.md)), so a command is checked, calculated and
reported exactly as a page is: the program turns words into the Runner's settings, and its reports into files. It is
released as one native program per platform that needs no .NET (see [Releasing](#releasing)).

```bash
interestengine savings 10000 5% 30 --contribution 200
interestengine mortgage 350_000 4% --fixed-period 10y --follow-up-rate 3%..6% --runs 1000
interestengine pension 5000 2%..8% 25 20 --tax nl --salary 60000
interestengine plan my-plan.json -o results
interestengine from-settings my-settings.json --tax-settings all
```

The program's own help is the reference: `interestengine help` gives the overview, `help <engine>` every flag of an
engine with its default, `help from-settings` running a settings file, `help <flag>` one flag in full, `help output` the
files and every column, and `help settings` the settings files and the tax rules. This page explains what it does, and
why.

## Commands

```
interestengine <engine> <values> [flags]
interestengine from-settings <settings file or link> [flags]
interestengine from-settings --example [flags]
interestengine help [<engine>] [<flag>]
interestengine help output | settings
interestengine --version
```

The first word names the engine, the values it can't do without come next, in a fixed order, and everything optional
is a flag.

| Engine | Values |
|---|---|
| `compound-interest`, also `savings` | `<starting amount> <return> <years>` |
| `loan` | `<amount> <rate> <term>` |
| `mortgage` | `<amount> <rate>` |
| `pension` | `<contribution> <return> <saving years> <payout years>` |
| `plan` | `<settings file or link>` |

- **Every value has a flag too** (`--starting-amount`, `--return`, `--years`, and so on), so a script can name them and
  a value from a settings file can be changed by name. Each is given once.
- **The mortgage needs no term**, as nearly every Dutch mortgage (*hypotheek*) runs 30 years; `--term` changes it. Its
  rate is the one of the fixed-rate period (*rentevaste periode*), so a range belongs to `--follow-up-rate`, the rate
  after it.
- **A loan with a fixed payment** (`--payment 300`) runs until it's paid off, and its term is how long the table goes
  on, as on the website. The summary says in which month it's paid off.
- **The plan is too big for flags**: a household with its accounts, homes, milestones and rules. It reads a settings file
  made on the website's Export page or by `--save-settings`, or a share link. `interestengine plan --example` runs the
  website's example plan.
- **`from-settings` runs a whole settings file**: every engine in it, each with the tax and inflation setting it names,
  or every combination the flags pick (see [Runs from a settings file](#runs-from-a-settings-file)).
  `interestengine from-settings --example` runs the website's examples, one of every engine.
- **Flags** take `--flag value` or `--flag=value`. The short ones are `-o`, `-s`, `-v`, `-q` and `-h`. A word that starts
  with `-` and a digit is a value (`--contribution -200`), and `--` ends the flags. A flag given twice is refused, unless
  it can repeat (`--part`, `--other-income`). A flag with a list, `--bands` and the column flags, takes every word up to
  the next flag (see [Writing values](#writing-values)).
- **A mistake is named, with the way out.** An unknown engine or flag gets a suggestion (*Unknown engine 'mortage'. Did
  you mean 'mortgage'?*), and every refusal names the flag, the value or the place in the file, and says how to put it
  right: *'7.9' isn't a rate: write it with a %, like 7.9%.*
- **`--version`** prints the release and its commit, `interestengine 1.0.0+3f2a9c1`. A build of one's own says
  `0.0.0-dev`.

## Where the settings start

Every command starts from one base, then takes the values, then the flags. A flag always wins.

| Base | Chosen by | Starts from |
|---|---|---|
| Plain | nothing | The engine with plain defaults, plus the values. |
| The example | `--example` | The website's example for the engine, with the website's shared settings, as a first visitor sees the page: the Dutch inflation history (0.2 % to 4.4 %), the newest Dutch tax rules and the website's start year. |
| A file | `--settings`, `-s` | An engine of the command's kind in a website settings file or share link, with the shared settings and the inflation and tax setting it names: the first of its kind, unless `--engine-settings` picks others. `-` reads the file from standard input. |

**Why plain.** A page on the website starts from a worked example because it needs something to show. A command should
do what it says: `interestengine savings 10000 5% 30` is 5 % on 10,000 for 30 years, not that plus the example's 200 a
month, growing with prices. So a plain calculation holds nothing the command doesn't say: no inflation, no taxes, no
growth and no random futures, from this year on. Where an engine needs a choice anyway, it takes the website's default:
paid monthly (a pension yearly), an effective rate (a mortgage's nominal, as Dutch lenders charge it), an annuity. Those
say what a rate means; they don't assume something about one's life the way inflation does.

**A flag the calculation would ignore is refused.** On the website a field that doesn't count is hidden. On a command
line it would silently do nothing, and the result would read as if it had counted. So the program checks, on the final
settings, that every flag it was given counts, and stops with the reason when one doesn't:

```
$ interestengine mortgage 350000 4% --income 65000
--income only counts when the mortgage is taxed. Add --tax nl, or leave --income out.
```

The incomes, the salary, the state pension, the pension accrual and the asset classes count only when taxed; `--payment`
only for a fixed-payment loan; `--follow-up-rate` only when the rate isn't fixed for the whole term;
`--home-value-growth` only with a home value; the contribution's growth and timing only with a contribution; `--runs`
only with a range, and the seed and the movement only with random futures; `--negative-debt` only for the loan and the
mortgage; and the flags about files only when files are written. A value the base already has is fine
(`--inflation 0%`): the rule is about flags, not values, so `interestengine mortgage --example --income 70000` is fine
too, as the example is taxed.

**Taxes are off until named.** `--tax <country>[:<year>]` picks a country's rules from the figures the website has (see
[data.md](data.md)), by its two-letter code or its name (`nl`, `netherlands`, `de`, `european-union` or `eu`), and its
newest year unless one follows (`nl:2025`). It wins over the tax setting of every run, as a flag always wins.
`--tax none` takes the taxes off a file or the example. Rules of one's own, made on the website's Settings page, come
with a settings file as a tax setting, and `--tax-settings` picks them by name. On the plain base a taxed mortgage needs
`--income` and `--home-value`, as the imputed rent (*eigenwoningforfait*) comes from the home's value, and a taxed
pension needs `--salary`, as the room to deduct (*jaarruimte*) comes from it. Without them the result would be wrong
without saying so.

## Settings files

- **One format: the website's settings file**, the one its Export page writes (see
  [runner.md](runner.md#settings-files)): the shared settings (the start year and the random futures), a list of
  inflation settings, a list of tax settings, and a list of engines of each kind, every one with a name of its own, like
  *Mortgage 2*. Each engine names the inflation setting and the tax setting it uses. `--settings` reads the file with
  `SettingsFile.Read` and imports it over the website's examples, the way the Export page imports it, so a file made on
  the website runs here unchanged, and a file written by hand only needs what differs from the example. A share link
  (`…#settings=…`) works the same, and nothing is fetched: the settings are in the link itself. A file's name doesn't
  matter, its contents do.
- **The tax rules are in the file.** A tax setting is written with its rules, so a command runs the rules the file was
  written with, also when the program has newer figures. A file of version 1, with a page per engine, still runs.
- **An engine command runs the first engine of its kind** in the file, and says so when there are more:
  *my-settings.json has 2 mortgages; this runs the first, 'Mortgage'.* `--engine-settings` picks others by name, or
  `all`. A file without an engine of the command's kind is refused, never run with the website's example in its place,
  as a result from settings nobody gave is the worst kind of wrong. A file without the shared settings takes the
  website's, as the Export page does.
- **Its problems are the Export page's**: not a settings file, made by a newer version of the website, too large, or an
  item a run needs that can't be read, each with exit code 3. A settings issue in a file names its place in it, such as
  `engines.plan[0].accounts[1].interestRate.maximum`.
- **`--save-settings`** adds `<name>-settings.json` to the files: what the command ran, as a website settings file with
  the shared settings, every engine that ran, and the inflation and tax settings they ran with, each holding the values
  that ran. A setting a flag changed is named after what it holds, like *Inflation 1% to 3%*, so it isn't mistaken for
  the one it came from. The Export page imports it, and `--settings` and `from-settings` read it to the same runs.
  `interestengine plan --example --no-tables --save-settings` writes just the example plan, to edit and run.

## Runs from a settings file

A settings file can hold several engines, tax settings and inflation settings, so one command can run all of them:

```
interestengine <engine> --settings <file> [--engine-settings <names>] [--tax-settings <names>] [--inflation-settings <names>] [flags]
interestengine from-settings <file or link> [--engine-settings <names>] [--tax-settings <names>] [--inflation-settings <names>] [flags]
```

| Flag | Not given | `all` | Names |
|---|---|---|---|
| `--engine-settings` | An engine command: the first of its kind, with a warning when there are more. `from-settings`: every engine. | Every one (of the kind, for an engine command). | Those, in the order named. |
| `--tax-settings` | Each engine its own. | Every one. | Those. |
| `--inflation-settings` | Each engine its own. | Every one. | Those. |

**Why "its own".** Each engine already says which tax and inflation setting it uses. Taking the first of the list would
pass over that choice, and taking every one would multiply the runs of every plain command. So not giving a flag runs
what the file says: the website's examples give 5 × 1 × 1 = 5 runs.

**Every combination.** The runs go engine by engine, then tax setting by tax setting, then inflation setting by
inflation setting (`SettingsFile.Runs`), so their count is always engines × tax settings × inflation settings. For a
file with six engines, three tax settings and two inflation settings:

| Command | Runs |
|---|---|
| `interestengine mortgage -s my-settings.json` | 1: the first mortgage, with its own settings |
| `interestengine mortgage -s my-settings.json --engine-settings "Mortgage 2"` | 1 |
| `interestengine from-settings my-settings.json` | 6: every engine, each with its own settings |
| `interestengine from-settings my-settings.json --engine-settings "Mortgage 2" --tax-settings all --inflation-settings all` | 6: one engine through every tax and inflation setting, 1 × 3 × 2 |
| `interestengine mortgage -s my-settings.json --engine-settings all --tax-settings all` | 6: both mortgages under every tax setting, each with its own inflation, 2 × 3 × 1 |
| `interestengine from-settings my-settings.json --inflation-settings all --runs 2000 -o results --run-folder` | 12, with 2,000 random futures each, in one folder |

- **Names match as on the website**: without regard to case or the spaces around them. A name with a space needs quotes,
  `--engine-settings "Mortgage 2"`. An unknown name is refused with the nearest one and the names the file has:
  *my-settings.json has no tax setting 'Germny'. Did you mean 'Germany 2025'? It has Netherlands (newest), Germany 2025
  and Belgium 2026.* A name given twice runs once, with a warning, and `all` together with names is refused.
- **An engine command takes its own kind**: `--engine-settings Pension` on `mortgage` is refused with the command that
  runs it. The three flags need a file, or `--example`.
- **A flag always wins**, also over a setting picked by name. A flag that changes a value (`--tax`, `--inflation`,
  `--movement`, `--runs`, `--seed`…) changes it in every run it counts in. When that makes runs come out the same, it's
  said: *--tax nl gives every run the same rules, so the runs of the 3 tax settings come out the same.* So is a tax
  setting on an engine without taxes: *Loan isn't taxed, so its 2 runs with different tax settings come out the same.*
  They still run, so the count stays easy to predict.
- **`from-settings` takes the flags every engine shares** (`--inflation`, `--start-year`, `--runs`, `--bands`, `--seed`,
  `--movement`, `--correlation`, `--persistence`), `--tax` and the output flags. An engine's own flag, like `--amount`,
  is refused with the command that takes it. A shared flag that counts in some runs only is said before they start,
  naming the runs it doesn't count in; one that counts in no run is refused, as for one engine.
- **A tax or inflation setting a run needs must be there.** A taxed engine that names no tax setting the file has, or an
  engine without an inflation setting, is refused before anything runs, with exit code 1, unless `--tax-settings` or
  `--tax` (`--inflation-settings` or `--inflation`) gives it one. An untaxed engine without one runs, as nothing uses
  it. A missing name reads as none, never as the standard name, which differs by language. Only a file edited by hand
  can leave one out: the website never does.
- **Every run is checked before the first one calculates.** An issue names the run and its place in the file
  (`engines.mortgage[1].termYears`), with exit code 1, and nothing is calculated.

**Before and during.** With more than one run, the runs are listed first, with the time each takes and all of them
together; the warning about a long run follows, as for one run, and `--quiet` leaves it out:

```
$ interestengine from-settings --example
5 runs, about 1 second in all: 5 engines × each engine's own tax setting × each engine's own inflation.
  1  Compound interest   Netherlands (newest)   Dutch history   about 1 second
  …
  4  Loan                                       Dutch history   about 1 second
  5  Plan                Netherlands (newest)   Dutch history   about 1 second
Ctrl+C stops it; runs that are done stay written.
Run 1 of 5 · Compound interest · Netherlands (newest) · Dutch history
```

The runs go one after another, each with its summary, and each run's files are written when it's done, so memory stays
at one run's. Ctrl+C stops the run in progress and keeps the finished ones (exit code 130); an error stops at its run
(exit code 1) and keeps the runs before it. Both say which runs were written: *Stopped during run 2 of 3: run 1 was
written, runs 2 and 3 weren't.*

## A plan without taxes

`--tax none` takes a plan's taxes off, and most plans then simply run untaxed. Two settings can't do without tax rules,
though: a net salary worked out from the gross income (`NetIncomeFromTaxation`), and a contribution to a pension without
an amount, which pays the most that can be deducted (it *maxes out*, see [plan.md](plan.md#rules)). A plan with them
still means something without taxes, so rather than refuse it, the program runs it on **rules that tax nothing**: blank
tax rules that keep only the deduction limit (*jaarruimte*) and the indexation of amounts of the rules the plan had.

- The net salary is the whole gross income.
- A contribution without an amount still pays the room to deduct of the plan's rules, only without the tax benefit.
- Before the run, a warning says what that means for this plan. It's one line, so a log keeps it whole; here it's
  wrapped:

  ```
  --tax none: the plan runs on rules that tax nothing, so its net salary is the whole gross income, and the
  contribution to Lijfrente still pays the room to deduct (jaarruimte) that Netherlands 2026 gives, without the tax
  benefit.
  ```

- The plan shows as untaxed: "no taxes" in the summary, and no taxes column or file.
- `--save-settings` saves the rules that ran: the rules that tax nothing, under a blank choice (`TaxChoice.Blank()`)
  and marked as changed, so the file holds them. The website then runs the plan as it ran here, and `--settings` reads
  it back to the same result.

Rules without a deduction limit, blank or one's own, can't pay a contribution without an amount, as every contribution
would then be deducted whole. The Runner refuses such a plan before it runs (`RequiresDeductionLimit`, see
[runner.md](runner.md#the-plan)): give the contribution an amount, or name rules that have a limit, like `--tax nl`.

The website doesn't do this: there an untaxed plan with these settings is still refused (`RequiresTaxes`), and its plan
builder asks for the taxes to be switched on.

## Writing values

| Kind | Written as | Refused, with a hint |
|---|---|---|
| Amount | `350000` or `350_000`, `1234.56`; `-200` where a withdrawal makes sense | `350.000`, `350,000`, a third decimal; `350k`, with the hint `350_000` |
| Rate | `4%`, `4.25%`, `-1%` | `4` or `0.04` |
| Range | `2%..8%`, lowest first | `8%..2%` |
| Duration | `30` or `30y` for years, `18m` for months | `1.5y`; months where the engine counts whole years |
| Year | `2040` | anything but a whole number |
| Growth | `none`, `inflation`, `2%`, `1%+inflation`, `1%+50%inflation` | |
| Choice | `interest-only`, `fixed-payment`, `real-estate` | anything else, with the choices listed |
| Income | `65000`, or `amount=65000,growth=2%,from=2030,until=2055` | |
| Loan part | `principal=50000,rate=3.5%,repayment=interest-only,term=30y`, and `fixed-period=` and `deduction-period=` | |
| Name | `house`, `plan-a`, `Plan_2` | see [Names](#names) |
| Bands | `50% 95%`, `99.9%`, `fan` | `95` or `0.95`; `0%` and `100%`; `95.25%`; a band twice; `50%,95%`; see [Bands](#bands) |
| Columns | `period closing_balance`, in any case | a list without a name; a name no table has is said, not refused: see [Choosing columns](#choosing-columns) |

- **Why the %.** Without it, `4` and `0.04` would both look like a rate, and one of them would be read wrong. With it
  every rate is plain to read. The CSV writes rates as fractions (`0.04`), which a spreadsheet formats as a percentage.
- **A list is words split by spaces**: `--bands 50% 95%`, `--columns period closing_balance`. A shell splits a
  command into words at its spaces already, so a list needs no quotes. Brackets would: zsh reads `[50%,95%]` as a
  pattern of file names and stops when no file matches. And with commas a list looks like one word. A list takes every
  word up to the next flag, a `--` or the end of the command. An engine's values may stand anywhere, so values typed
  after a list end up in it, and the message about the missing values says why, and how to put it right: *--bands takes
  every word up to the next flag: give the values before it, or end it with --.* An income or a loan part keeps its
  commas: it's one value with named parts, not a list.
- **Why no thousands separators.** `350.000` is 350 in English and 350,000 in Dutch. Refusing both separators means
  neither reader is surprised. Values are always written with a `.`, whatever `--decimal` says, as that flag is about the
  output.
- **An `_` between digits is dropped**, in every number: amounts, rates, durations, years, the random futures, and the
  numbers inside an income or a loan part. Unlike a `.` or a `,`, an `_` can't change what a number means, so it's there
  for reading a long one: `350_000`, `--runs 100_000`, `amount=65_000`. Any number of them may stand anywhere between two
  digits, the decimals included, so `1_000`, `1_0_0_0` and `1__000` are all 1000, as in C#, where the same rule holds.
  Checking that they split groups of three would refuse groupings that are right somewhere, such as `1_00_000` in India,
  to catch a missing digit that the summary shows anyway, as it writes every amount back with its separators. An `_`
  needs a digit on both sides, though: `1000_`, `-_200`, `1_.5` and `5_%` are refused, as a digit is more likely missing
  than meant. The two decimals of an amount count digits, so `1234.5_6` has two.
- **Why no `k` or `M`.** `m` already means months in a duration (`--term 360m`), so a million would differ from it only
  by a capital letter. Past a million the words differ by language: an English billion is a Dutch *miljard*, and a Dutch
  *biljoen* is a thousand times more, the trap of `350.000` again. And `1.255k` would be 1255, typed with three
  decimals where an amount takes two. So `350k` is refused, with the number written out in the hint (*write it out,
  like 350_000*), for amounts and whole numbers. Accepting them later would break nothing; taking them away from
  scripts that use them would.
- **Durations are years unless they say `m`**, everywhere, the loan's term included (`5` or `60m`). The summary repeats
  the term in words, so 60 years for a car loan won't go unnoticed.
- **No upper limits.** The Runner's limits against typing errors (at most 100 years, 100,000 random runs, and so on) are
  the website's: the program turns them off (`RunnerOptions.CheckLimits`, see [runner.md](runner.md#checks)) and warns
  about a long run instead (see [While it runs](#while-it-runs)). A 500-year loan or a million futures are accepted;
  only a number past the whole numbers the engines count with is refused, as it can't be stored at all. The engines'
  own rules are checked as on the website.

## Files and their names

Every file of a run starts with the same prefix: the time the command started, to the minute, and the program's name.
Then comes the run's name, the engine's or what `--name` says, and what the file holds. So
`interestengine mortgage --example`, started on 7 December 2026 at 14:32, writes:

```
2026-12-07-1432-interestengine-mortgage.csv
2026-12-07-1432-interestengine-mortgage-minimum.csv
2026-12-07-1432-interestengine-mortgage-maximum.csv
```

| File, after the prefix | When | What it holds |
|---|---|---|
| `<name>.csv` | always | the expected path: every range at its midpoint |
| `<name>-minimum.csv`, `<name>-maximum.csv` | a rate is a range | the minimum scenario (the lowest rates with the highest inflation) and the maximum (the other way round) |
| `<name>-percentiles.csv` | `--runs` | the median and the bands of the main figures over the random futures: P10, P25, P75 and P90 unless `--bands` picks others |
| `<name>-parts.csv` | `--part` | the mortgage's loan parts (*leningdelen*), a row per part per month |
| `<name>-accounts.csv` | the plan | the plan's accounts, a row per account per month |
| `<name>-taxes.csv` | a taxed plan | the plan's taxes, a row per year |
| `<name>-milestones.csv` | a plan with milestones | the plan's milestones, a row each |
| `<name>-settings.json` | `--save-settings` | the settings that ran, as a website settings file |
| `<name>-summary.txt` | `--save-summary` | the summary, with the command that made it and when |
| `<name>_raw.csv`, `<name>-accounts_raw.csv`, … | `--save-raw-output` | every table again, whole, right after the one with the columns `--columns` or `--drop-columns` picked (see [Choosing columns](#choosing-columns)) |

With a range, the parts, accounts and taxes files get a minimum and a maximum twin too (`<name>-accounts-minimum.csv`):
every table of a path has one per scenario. So the plan's example writes ten files.

- **Where they go.** `-o` names the folder, made when it isn't there, which can be any folder the system allows, spaces
  and all. `--run-folder` puts a run's files in a folder of their own, named with the prefix
  (`2026-12-07-1432-interestengine-mortgage/mortgage.csv`). `--no-prefix` gives short names, which the next run
  replaces. `--no-tables` writes no CSV files, only what `--save-settings` and `--save-summary` ask for. `-o -` writes
  the expected table to standard output and no files, so it can go straight into another command, with only the columns
  it needs:

  ```bash
  interestengine loan 15000 7.9% 5 -o - --columns period closing_balance | column -t -s ';'
  ```

- **The stamp is the local time to the minute**, `2026-12-07-1432`, without a colon, which can't be in a file name on
  Windows. Minutes are what one recognizes when looking for a run.
- **Nothing is overwritten.** When a name the run needs is taken, by a second run in the same minute say, the whole run
  moves to the next number, so its files still share one prefix: `2026-12-07-1432-2-interestengine-mortgage.csv`. Only
  `--no-prefix` replaces files, as it asks for fixed names.
- **Each file is written whole and then put in place**, from a temporary file, so a crash or Ctrl+C never leaves half a
  file.
- **The summary file** holds the command, the time, the summary and the disclaimer. Together with `--save-settings`
  it's everything needed to check up on a run, or run it again.
- **Several runs** share the command's prefix, and each run's files are named after its engine, and after its tax and
  inflation setting when more than one is picked, each in the characters of a file name (see [Names](#names)):
  `[<--name>-]<engine>[-<tax setting>][-<inflation setting>]`. Runs whose names come out the same get a number. So
  `interestengine from-settings my-settings.json --engine-settings "Mortgage 2" --tax-settings all` writes
  `2026-12-07-1432-interestengine-mortgage-2-germany-2025.csv` and its twins for each tax setting. `--save-summary` and
  `--save-settings` write one file for the whole command, named after `--name`, the engine command or `from-settings`
  (`2026-12-07-1432-interestengine-from-settings-settings.json`), and `--run-folder` puts every run in that one folder.
  `-o -` writes one table, so it's refused with more than one run.

### Names

A name, the engine's or what `--name` says, uses these 64 characters and nothing else: the letters A to Z and a to z,
the digits 0 to 9, `-` and `_`. They are the characters every system stores the same way and no program reads as
anything else:

- a space makes every command that uses the files need quotes;
- a dot is where an extension starts, and Windows drops one at the end of a folder name, which `--run-folder` makes. The
  program adds `.csv`, `.json` and `.txt` itself, so `--name car.csv` is refused with a hint of its own;
- accented letters (é, ü) are stored in different ways on different systems, so a name could change on its way to
  another computer;
- `\ / : * ? " < > |` can't be in a file name on Windows at all.

A name starts with a letter or digit, so no file starts with `-`, which other commands would take for a flag. Windows'
device names (`CON`, `PRN`, `AUX`, `NUL`, `COM0` to `COM9`, `LPT0` to `LPT9`) are refused in capitals or not, on every
system, so a name that works once works everywhere. A refusal writes out the whole set and names each character that
can't be used; one that can't be seen, such as a non-breaking space copied from a document, by its code (`U+00A0`).

A name has at most 195 characters: a file name can have 255 on Windows, macOS and Linux, and the longest prefix (35
characters, with a run number) and ending (25, `-accounts-minimum_raw.csv` with `--save-raw-output`) take the rest. The
limit is the same without that flag, so a name that works once works with every flag. When a file's whole path comes
to more than 218 characters, the most Excel on Windows opens, the program says so before it starts, and then writes the
files anyway.

## CSV

- **Separator `;`**, which spreadsheets in Dutch and most European settings split on, and which can't be mistaken for a
  decimal comma. `--separator` takes another character, or `tab`.
- **Decimal mark `.`**, or `,` with `--decimal ,`, which Excel set to Dutch needs to read a number. Never a thousands
  separator.
- **Rounded only when written.** Every figure is calculated with every digit: the yearly rows, the totals, the amounts in
  today's money. A number is rounded once, when it becomes text, in a file or on the screen: amounts to cents, rates and
  the price index to eight decimals, half away from zero, as the website shows them. `--exact` writes every digit the
  engine has.
- **Rates as fractions**: `0.05` is 5 %.
- **Labels in snake_case** on the first line, the same label for the same thing in every file. A field is quoted, as RFC
  4180 says, when it holds the separator, a quote or a line end, as a name in a plan can.
- **UTF-8 without a byte order mark, lines ending in `\n`**, which every spreadsheet reads and which keeps `cut` and
  `awk` clean.

## Columns

A row per period, a file per path:

```
$ interestengine loan 15000 7.9% 5 -o -
period;year;month;currency;opening_balance;adjustment;interest;closing_balance;total_adjustments;total_interest;payment;repayment;total_payments;total_repayments;interest_rate
1;2026;1;EUR;15000.00;-301.48;95.35;14793.87;-301.48;95.35;301.48;206.13;301.48;206.13;0.00635634
2;2026;2;EUR;14793.87;-301.48;94.03;14586.42;-602.96;189.38;301.48;207.44;602.96;413.58;0.00635634
```

The columns come in this order:

1. `period`, the month of the calculation from 1, or its year in a yearly table; `year` and `month`, the calendar year
   and month (a yearly table has no month); and `currency`, `EUR`, so that a second currency changes no file's layout;
2. the money every result has: `opening_balance`, `adjustment` (money in, or out below zero), `interest`,
   `closing_balance`, `total_adjustments` and `total_interest`;
3. the engine's own money (below);
4. `interest_rate`;
5. with inflation, `inflation_rate`, `real_interest_rate` and `price_index`, then every money column again in today's
   money, with `_real` added to its label;
6. text, such as the milestones the plan reached that month, split by `|`, last.

- **There's no row 0.** Period 1's `opening_balance` is where the calculation starts, and every calculation starts in
  January of its start year.
- **Running totals.** Every `total_` column adds up from period 1, so `total_interest` is all the interest so far.
  `price_index` is the inflation so far: `1.10408080` means prices are 10.4 % higher than at the start.
- **A yearly row** (`--yearly`, or a yearly engine) adds up its months the way the website's yearly table does
  (`ScenarioReport.Yearly`): money that comes and goes is summed, the balances are the year's first opening and last
  closing balance, the totals the last month's, and the rates compound. A loan of 18 months has a last yearly row of
  six months.
- **A column the calculation can't fill is left out**, rather than written full of zeros: the inflation columns without
  inflation; the tax columns without taxes; the partner's without a partner; the shortfall and planned contribution
  without a withdrawal; the home value and equity without a home value; the pension's alternative without taxes, as
  it's there to compare the tax effects; and the parts file without extra parts.
- **A record every row has once becomes columns with a prefix**: the pension's alternative
  (`alternative_closing_balance`), the plan's cash (`cash_closing_balance`). **A list inside a row becomes a long file**,
  with a column naming the item: the mortgage's parts (`part`), the plan's accounts (`account`, `kind`). A spreadsheet's
  filter or pivot table picks one out, and a plan with nine accounts doesn't need ninety columns. What comes once a year
  goes to a yearly file: the plan's taxes.
- **Debts are positive** in the loan's and the mortgage's files, where the balance is what's owed, and **negative in the
  plan's**, where a debt counts against net worth. `--negative-debt` turns the loan's and the mortgage's balance columns
  over, as the plan shows them. Payments, repayments and the tax columns stay as they are, and in the percentiles file
  the order turns over too: the lowest percentile becomes the largest debt.

| File | Its own columns |
|---|---|
| compound interest | `contribution`; with a withdrawal `shortfall` and `planned_contribution`; taxed `tax`, `total_tax` and `deferred_tax` |
| loan | `payment`, `repayment`, `total_payments` and `total_repayments` |
| mortgage | the loan's, and `deductible_interest`; with a home value `home_value` and `equity`; taxed `imputed_rent`, `excess_imputed_rent_deduction`, `tax_benefit`, `net_payment`, `total_tax_benefit` and `total_net_payments` |
| mortgage `-parts` | `part` (1 is the main part), then a loan's columns |
| pension | `contribution`, `payout`, `total_contributions` and `total_payouts`; taxed `deducted_contribution`, `tax_refund`, `net_contribution`, `payout_tax`, `net_payout`, `total_tax_refunds`, `total_payout_tax`, `total_net_payouts` and `advantage`, and the money invested instead, from `alternative_opening_balance` to `alternative_deferred_tax` |
| plan | the money every result has, where the balance is net worth; `income`, `expenses`, taxed `taxes`, with a home `home_value`, and the cash from `cash_opening_balance` to `cash_closing_balance`. Its `interest_rate` is the month's return on net worth, and `milestones` come last |
| plan `-accounts` | `account` (its name, unique in a plan), `kind` (`pot`, `loan`, `debt`, `pension` or `mortgage`), `currency`, `opening_balance`, `deposits`, `withdrawals`, `interest` and `closing_balance` |
| plan `-taxes` | `period`, `year` and `currency`, then the income tax (box 1): `own_income`, `deducted_contributions`, `taxable_payouts`, `imputed_rent`, `deductible_interest`, `excess_imputed_rent_deduction`, `taxable_income`, `income_tax`, `income_tax_on_own_income` and `settlement`; and box 3: `capital`, `debts`, `debt_interest`, `capital_return`, `taxable_capital`, `capital_tax` and `losses_carried_forward`. With a fiscal partner, the income tax columns again with `partner_` |
| plan `-milestones` | `milestone` (its id) and `name`; the `period`, `year` and `month` it's reached in the expected path, `minimum_period` and `maximum_period`; with random futures, `share` (of the futures that reach it) and `period_p10_0` to `period_p90_0`, the month's median and bands over the futures that reach it |

The percentiles file has, for each figure the Runner measures over the futures, its percentiles from the lowest to the
highest, named after its column: `<column>_p10_0`, `_p25_0`, `_median`, `_p75_0` and `_p90_0` for the standard bands,
or those of `--bands` (see [Bands](#bands)), and the same again in today's money (`closing_balance_real_p10_0`). Its rows are
the periods the Runner records them (see [runner.md](runner.md#running)): every period of a yearly engine or of a
monthly calculation of ten years or less, and otherwise the year ends.

| Engine | Figures |
|---|---|
| compound interest | `closing_balance`, `total_interest`, `total_adjustments` |
| loan | `closing_balance`, `total_interest`, `total_payments` |
| mortgage | `payment`, `closing_balance`, `home_value`, `equity`, `total_interest`, `total_tax_benefit`, each when its column is written |
| pension | `closing_balance`, and taxed `alternative_closing_balance`, `advantage` and `total_net_payouts` |
| plan | `closing_balance`, net worth |

The website's example random run isn't written: it's one future picked to look typical, and the percentiles describe
them all.

## Choosing columns

`--columns` writes only the columns it names, in the order named, and `--drop-columns` every column but those, in the
table's own order:

```
$ interestengine loan 15000 7.9% 5 -o - --columns period closing_balance
period;closing_balance
1;14793.87
2;14586.42
```

- **One rule for every table.** The flags only pick columns, by the labels on the first line, in every table a run
  writes: the expected path, the minimum and maximum scenarios, the parts, accounts, taxes and milestones, the
  percentiles and the table of `-o -`. Each keeps the named columns it has, so `--columns period account
  closing_balance` gives the plan's accounts all three and the plan's own file two. No table is treated apart, so a
  script can count on one rule, and what a table holds is the same as without the flags, with fewer columns. The
  settings and summary files have no columns and stay as they are.
- **Each name is one column**, as the first line spells it: `closing_balance` doesn't bring `closing_balance_real` or
  the percentiles' `closing_balance_median` along, so what a command writes can be read off the command. A name matches
  in any case, and the table writes its own spelling.
- **`--columns` keeps the order named**, so a file comes out the way it's read: `--columns closing_balance period` puts
  the balance first. `--drop-columns` keeps the table's order, as it only names what to leave out. Both together are
  refused, as each picks the columns, and so is either with `--no-tables`, which writes no table.
- **What changes nothing is said, and the run goes on.** Before it calculates, the program names what no table of the
  run has, with the column most likely meant (*--columns closing_balanse: no table of this run has that column. Did
  you mean 'closing_balance'?*), and a name given twice. A yearly table has no `month`, a run without inflation no
  `_real` columns, and with `-o -` only its one table counts.
- **A table left without columns is written empty**: a file with nothing in it, not even a line, so a run writes the
  same files whatever it keeps, and a script that reads them finds each one. The program says so before it starts
  (*--drop-columns keeps no column of loan.csv, so it's written empty.*), and the summary gives it 0 rows. With `-o -`
  nothing is written to standard output.
- **Not a setting.** `--save-settings` doesn't keep them, as it doesn't keep the bands: they change what is written,
  not what is calculated. The summary's values are the same, and the summary file starts with the command, flags and
  all.

`--save-raw-output` writes every table a second time, whole, as a run without the column flags writes it, right after
the one with the columns picked: `<name>_raw.csv` after `<name>.csv`, `<name>-accounts_raw.csv` after
`<name>-accounts.csv`, and so on. So a run can keep a short file to read and the whole one to check it against. A raw
file is written in the run's style: its separator, decimal mark, `--exact`, `--yearly` and `--negative-debt`. The `_raw`
goes before the extension, so it's still a `.csv` that a spreadsheet opens. Without `--columns` or `--drop-columns`
each raw file is the same as its table, which the program says before it starts; it writes both. With `-o -` the flag
is refused, as no file is written.

## Bands

`--bands` picks the bands of the random futures that the percentiles file and the summary have: shares with a %, like
`--bands 50% 95%`, or `fan` for six at once, 50, 80, 90, 95, 98 and 99 %. A band is the middle share of the futures,
so 95 % runs from P2.5 to P97.5, with as many futures below it as above (see [runner.md](runner.md#bands)). The median
is always there. Without the flag the bands are the website's: 50 %, the likely range, and 80 %, the wide range.

- **Enough futures for each.** A band needs ten futures beyond each of its edges, 2,000 for every percent it leaves
  outside, and every run needs at least 100, for the standard bands. So `--runs 50` is refused, and so is
  `--runs 1000 --bands 99%`, with the futures it needs and the widest band that 1,000 allow: *--bands 99% needs at
  least 2,000 random futures, so that ten lie beyond each edge (P0.5 and P99.5): write --runs 2000 or more, or a
  narrower band, like 98%, which 1,000 allow.* Fewer than 100 futures in a settings file is the Runner's issue
  instead, with its place in the file and exit code 1.
- **Any share above 0 % and below 100 %**, in steps of 0.1 %, in any order, each once. 100 % would be just the lowest
  and the highest future, which the minimum and maximum scenarios already bound, and 0 % just the median.
- **Every name keeps its decimals.** A percentile's column says it with at least one decimal, `_p2_5` and `_p25_0`, so
  the 2.5th and the 25th percentile can't be mixed up, and with two where it has them, `_p0_05`. The standard bands
  are named that way too: `closing_balance_p10_0`, where earlier versions wrote `closing_balance_p10`.
- **Not a setting.** `--save-settings` doesn't keep the bands: they change what the files show, not what is
  calculated, so the same command with other bands runs the same futures.
- **Wider than a spreadsheet.** Every band adds two columns per figure, twice with inflation, so a taxed mortgage with
  a home value and inflation has 23,992 with all 999 bands. A file of more than 16,384 columns, the most that Excel and
  LibreOffice open, is written in full, and the program says so before it calculates. It counts the columns
  `--columns` or `--drop-columns` keep, and says a raw file that wide on its own.

## The summary

After the run, the program prints the settings in words and the report's headline values, the ones the website shows
above its tables and in its words, then the files it wrote and the disclaimer:

```
$ interestengine savings 10000 2%..8% 30 --contribution 200 --runs 1000
Compound interest in EUR: 10,000.00 at 2% to 8% for 30 years, 200.00 a month. No inflation, no taxes.
1,000 random futures, seed 42.

                   most likely   likely range               wide range (8 in 10)
  Final balance     207,526.84   189,602.09 to 226,336.47   176,321.16 to 242,262.80
  Interest earned   125,526.84   107,602.09 to 144,336.47    94,321.16 to 160,262.80
  Contributions      72,000.00

Wrote 4 files:
  2026-12-07-1432-interestengine-compound-interest.csv               the expected path, 360 rows
  2026-12-07-1432-interestengine-compound-interest-minimum.csv       the minimum scenario, 360 rows
  2026-12-07-1432-interestengine-compound-interest-maximum.csv       the maximum scenario, 360 rows
  2026-12-07-1432-interestengine-compound-interest-percentiles.csv   the futures' percentiles, 30 rows
```

Without random futures it's the expected path, with the range between the minimum and the maximum scenario where they
differ. With them it's the most likely value (the median), the likely range (P25 to P75) and the wide range (P10 to
P90, 8 in 10 futures). With inflation, a line under an amount says it in today's money. A plan adds when each milestone
comes, with random futures in how many of them, and the taxes over the years.

With `--bands`, the summary has the bands asked for, two at most, so it stays readable in a terminal: with three or
more, the narrowest and the widest, and a line after the table that the percentiles file has all of them. The standard
bands keep the website's names, and another is named by its share:

```
$ interestengine savings 10000 2%..8% 30 --contribution 200 --runs 1000 --bands 50% 95%
Compound interest in EUR: 10,000.00 at 2% to 8% for 30 years, 200.00 a month. No inflation, no taxes.
1,000 random futures, seed 42.

                   most likely   likely range               middle 95%
  Final balance     207,526.84   189,602.09 to 226,336.47   164,544.62 to 262,151.65
  Interest earned   125,526.84   107,602.09 to 144,336.47    82,544.62 to 180,151.65
  Contributions      72,000.00
```

A milestone's months take the same bands, over the futures that reach it.

## While it runs

- **Before a long run, a warning.** When the Runner's estimate (`RunEstimate`, measured on this computer) comes to more
  than 15 seconds, where the website starts showing its notice, or the run needs more than 1 GB of memory, the program
  says so before it starts, and how to stop it:

  ```
  $ interestengine plan --example --runs 100000
  This takes a while: 100,000 random futures over 40 years, about 28 minutes, and 130 MB of memory.
  Ctrl+C stops it.
  ```

  The memory counts 32 bytes per figure per recorded period for every future (the nominal and the real amount), and the
  paths kept for the files. It is compared with what .NET may use, which in a container is the container's limit: when
  the run needs more, the warning says it will most likely run out.
- **Progress.** While the futures run, one line shows how far it is and how long is left, updated in place and cleared at
  the end. It shows only on a terminal, and only when the run takes more than a second.
- **`--verbose`** (`-v`) puts every step on its own line with the time: what was read, the settings in words, the
  scenarios, the futures every second, and every file written. No line is updated in place, so it reads well in a log.
- **`--quiet`** (`-q`) shows nothing but errors: no warning, no progress and no summary.
- **Standard error** gets all of it but the summary, so it never mixes with the table of `-o -`, which sends the summary
  there too.
- **Ctrl+C** stops a run before its next future, and nothing of it is written. Runs of the same command that were done
  stay written (see [Runs from a settings file](#runs-from-a-settings-file)).
- **A percentiles file wider than a spreadsheet** is said before the run: *The percentiles file has 23,992 columns, more
  than a spreadsheet opens (16,384). It's written in full; Excel and LibreOffice show the first 16,384.* So are the
  column flags' names that change nothing, and the tables they leave empty (see [Choosing columns](#choosing-columns)).

A run can take as long and as many futures as one likes, so three things can still stop it, and each says so:

- **Numbers past what a `decimal` holds**, about 7.9 × 10²⁸, as a pot growing 8 % a year for 800 years reaches. The
  message says where it got to and what to change.
- **Memory running out.** The program says what it was doing, what the run needs, what the computer has, and that fewer
  `--runs`, or fewer years, need less. Nothing is half written.
- **The system stopping it.** On Linux the system usually ends a program that takes more memory than there is, without
  telling the program: the shell then says it was killed, with exit code 137, and the warning beforehand is the
  explanation. Windows refuses the memory instead, so the program can say so, and macOS moves memory to disk, so the run
  slows down rather than stops.

| Exit code | Means |
|---|---|
| 0 | Done: the run was written, or help or the version shown. |
| 1 | The settings break a rule of the engine, an engine names no tax or inflation setting a run needs, or the calculation outgrew decimals or memory. |
| 2 | The command can't be used: an unknown engine or flag, a value that can't be read or is missing, a name that can't be used, a flag that wouldn't count, or too few futures for the bands. |
| 3 | A file can't be read or written. |
| 130 | Stopped with Ctrl+C: nothing of the run in progress is written; runs that were done stay. |

## Inside

`Program.cs` only hands its arguments to `ConsoleApplication.RunAsync(args, environment)`, which returns the exit code.
The `ConsoleEnvironment` carries what the program gets from the system: standard output, error and input, the current
folder, whether the output and the errors go to a terminal, a `TimeProvider` for the stamp and this year, the memory
.NET may use, and Ctrl+C as a cancellation token. So a test passes string writers, a temporary folder and a fixed
time, and runs the whole program in memory.

A command goes through four parts:

1. **The command line** (`CommandLine/`) turns words into a command, with a table of flags per engine: each flag's
   parser, help, default, and when it counts.
2. **Settings** (`Settings/`) builds the runs: the engine's Runner settings from the base, the values and the flags, or
   one per combination a settings file gives, and refuses the flags that wouldn't count.
3. **Running** (`Running/`) calculates every run, one after another, through the engine's runner, with the limits
   against typing errors off (`RunnerOptions.CheckLimits = false`), and shows the warning and the progress.
4. **Output and Texts** (`Output/`, `Texts/`) turn the report into files and words: the names, the columns, the ones a
   run keeps, and the CSV writer that every table's lines go through; the help, the summary, and a message per kind of
   settings issue, in English, as the website writes them in English and Dutch.

The program uses invariant globalization, so numbers are read and written the same way on every computer, whatever its
language. It stays free of reflection, so that it compiles ahead of time: the build already reports what wouldn't.

## Releasing

The program is released as one native program per platform, compiled ahead of time (NativeAOT). It needs nothing but the
system's C library, starts in milliseconds and holds every country's tax figures. On Linux it needs glibc 2.34 or newer
(Ubuntu 22.04, Debian 12, RHEL 9 and later). Its random futures run a little slower than under .NET's just-in-time
compiler, 1.6 s against 1.3 s for the savings example's 1,000.

| Platform | Built on | Download |
|---|---|---|
| Linux, Intel/AMD | `ubuntu-22.04` | `interestengine-linux-x64.tar.gz` |
| Linux, Arm | `ubuntu-22.04-arm` | `interestengine-linux-arm64.tar.gz` |
| Windows, Intel/AMD | `windows-latest` | `interestengine-win-x64.zip` |
| Windows, Arm | `windows-11-arm` | `interestengine-win-arm64.zip` |
| macOS, Apple silicon | `macos-latest` | `interestengine-osx-arm64.tar.gz` |
| macOS, Intel | `macos-latest`, cross-compiled | `interestengine-osx-x64.tar.gz` |

Both Macs are built by the same job, one after the other. With a job each, the release asked for two macOS runners at
once, and the second often waited for a runner that never came online until it timed out; with one, a release needs
only one Mac.

- **Release** (`.github/workflows/release.yml`) runs when a version tag such as `v1.0.0` is pushed:
  1. the tests, as CI runs them: it calls `ci.yml`;
  2. per platform (the two Macs in one job), `dotnet publish src/InterestEngine.ConsoleApp --configuration Release --runtime <platform>
     -p:Version=<version> -warnaserror`, then an archive holding one folder with the program, `LICENSE`, `README.md` and
     `DATA-SOURCES.md`, but not the debug symbols the publish puts next to it. The switch has a dash here, where CI has
     a slash, because on Windows the step runs in Git Bash, which takes an argument starting with `/` for a path and
     rewrites it. A platform that fails doesn't cancel the others, so one run shows them all;
  3. the release: `SHA256SUMS`, a build provenance attestation per archive, and a GitHub release with the archives and
     notes generated from the commits (`gh release create <tag> --verify-tag --generate-notes`).

  It needs `contents: write`, `id-token: write` and `attestations: write`, and nothing secret: the workflow's own token
  creates the release.
- **The version.** The project sets `0.0.0-dev`, so a build of one's own says so. A release sets its tag's version, and
  the SDK adds the commit: `interestengine 1.0.0+3f2a9c1`.
- **The names hold no version**, so `releases/latest/download/interestengine-linux-x64.tar.gz` always gives the newest.
  The README and the website's home page link there, and `--version` and the release page say which it is. The first
  tag should therefore exist before the home page's link reaches `main`.
- **CI checks it on every push** (`ci.yml`): it publishes the program for linux-x64, compiled ahead of time, with
  `/warnaserror`, so code that can't be compiled that way fails on its branch, not on the day of a release. The
  website's image never contains the program (see [web.md](web.md#deploying)).
- **The programs aren't signed**, as that takes a paid certificate per platform. So macOS asks before it runs one
  downloaded in a browser (`xattr -d com.apple.quarantine interestengine` lifts that), and Windows SmartScreen asks once
  ("More info", then "Run anyway"). A download can be checked against `SHA256SUMS` with
  `sha256sum -c SHA256SUMS --ignore-missing`, and `gh attestation verify <archive> --repo Loiiise/InterestEngine` shows
  it was built by this repository's release workflow, from the commit of its tag.

To release, push a version tag: `git tag v1.0.0 && git push origin v1.0.0`. Nothing is published before that, nor by a
run that fails: the release is made only after all six archives are built. After a failed run, re-run it if GitHub
hiccuped; otherwise delete the tag (`git tag -d v1.0.0`, then `git push --delete origin v1.0.0`), fix the problem, and
tag the fix.

## Left out

- Other currencies. There's only the euro, so there's no `--currency` yet; the column is ready for it.
- `k` and `M` in numbers, for the reasons in [Writing values](#writing-values): their hint writes the number out with
  an `_` instead.
- Bands in a settings file: `--bands` is a run option, as `RunnerOptions.Bands` is, so `--save-settings` leaves it out
  and a command says it again.
- Splitting a percentiles file wider than a spreadsheet: it's written whole, with the warning, unless the column flags
  keep fewer.
- A check of a milestone's months against the bands: they're over the futures that reach it, which may leave fewer
  than ten beyond an edge. The `share` column says how many reach it.
- Futures on all cores, which needs a change to the Runner. Without limits, long runs are where it would show.
- Duplicate running totals (`accumulated_interest` next to `total_interest`), and a count of years next to `year`, which
  is `year` minus the start year plus one.
- The example random run and the headline values as files: the summary file has the headline values.
- A pattern of columns, such as `*_real`, or a name that brings its `_real` twin and its percentiles along: each name is
  one column, so what a command writes can be read off the command.
- Other columns per file: one choice holds for every table of a run. A second run, with its own `--name`, writes others.
- Renaming columns: a label is the same thing in every file, which scripts and these docs rely on.
- Excel's `sep=` line and a byte order mark, which break other readers.
- Dutch texts in the program. The terms are in parentheses, as in these docs.
- A file with a single engine's settings as JSON: `--settings` reads the website's settings file.
- Runs side by side on several cores: they go one after another, so memory stays at one run's.
- Picking engines or settings by position or by pattern (`Mortgage*`).
- Choosing a release by a file's export date: a file runs on the program at hand, with the rules it holds.
- An untaxed plan on rules that tax nothing on the website too: there, untaxed still means the taxes are off.
- Signing for Windows and macOS, Homebrew, winget and Scoop, an Alpine (musl) build and a Docker image.

## Where to look in the code

`src/InterestEngine.ConsoleApp/`:

| Location | What's there |
|---|---|
| `Program.cs`, `ConsoleApplication.cs` | The entry point, and a command from start to end: help, the settings, the warnings, the runs with their list and where they stopped, the files and the summary. |
| `ConsoleEnvironment.cs`, `ExitCodes.cs`, `UsageException.cs` | What the program gets from the system, what it returns to the shell, and the refusal of a command that can't be used. |
| `CommandLine/` | `Parser` (words into a command, a list taking every word up to the next flag), `Flags` (every flag: its parser, help, default and when it counts), `Engines` (the engines, their values and examples) and `Suggestions` (the nearest name to a typo, also among the names of a settings file). |
| `Values/ValueReader.cs` | Every kind of value, read or refused with its hint, after the `_` between digits are dropped, the bands of `--bands` included; and the hint that writes out a number with `k` or `M`. |
| `Settings/` | `SettingsBuilder` (the base, the values and the flags into Runner settings, and the refusals, too few futures for the bands and both column flags among them), `SettingsRuns` (which runs a command makes from a settings file, their names and files, and what's said or refused about them), `SettingsSource` (a file, a link or standard input), `TaxCountries` (`--tax`), `UntaxedPlans` (a plan on rules that tax nothing, and its warning) and `SavedSettings` (`--save-settings`). |
| `Running/` | `Calculations` (each engine through its runner, the tables of its report and their labels before the run, and the progress of the futures), `PlanCalculation` (the plan's tables and their labels), and `Status` (the warning, the progress line and `--verbose`, and the estimate of time and memory). |
| `Output/` | `RunNames` (the prefix, the names and their characters), `Tables` (the columns and labels of every file, the percentiles' names, and `TableLines`, which writes every table's lines with the columns kept), `ColumnChoice` (the columns `--columns` keeps or `--drop-columns` drops, and what's said about names that change nothing and tables left empty), `CsvFormat` and `RunFiles` (each file written whole, then put in place, and the raw twins). |
| `Texts/` | `Help`, `Summary` (with the bands it shows), `Texts` (the settings and the plan in words), `IssueTexts` (a message per kind of settings issue), `Words` (amounts, rates, durations, sizes and times in words, wrapping, and the disclaimer) and `Names` (kebab-case names, and lists joined with "and" or "or"). |

The release is `.github/workflows/release.yml`, and `ci.yml` publishes the program for linux-x64 on every push.

The tests in `tests/InterestEngine.ConsoleApp.Tests` run the whole program in memory: `TestSupport/TestConsole.cs`
gives it string writers, a temporary folder of its own and a clock fixed at 7 December 2026, 14:32:07. The Runner's
report is their oracle. The engines are tested where they live, so these tests check what the program adds: the words
that become settings, and the report that becomes files.

- The command line (`CommandLineTests`, lists among them), every value read or refused (`ValueTests`, with an `_`
  between digits in every kind of number, one without a digit on both sides, and `k` and `M` written out) and help
  (`HelpTests`).
- Per engine, the settings (`…CommandTests`: the plain base, each flag and the example, compared as their `RunnerJson`)
  and the files (`…OutputTests`: each cell the report's value rounded once, `--yearly` as `ScenarioReport.Yearly`, the
  columns left out, the scenarios and the percentiles).
- The refusals, each both ways (`RefusalTests`), the taxes (`TaxTests`) and a plan without taxes (`UntaxedPlanTests`).
- Settings files in and out (`SettingsFileTests`, `SaveTests`): a file, a link and standard input, and a saved file that
  reads without a problem and runs to the same result.
- Runs from a settings file (`FromSettingsTests`, `MultipleRunsTests`): the defaults and every way of picking, the
  combinations and their order, names matched and refused with their suggestion, the warnings when runs come out the
  same, the list before the runs, the checks of every run first, the files of each run and the command's, and stopping
  part-way.
- Names and files (`NameTests`, `NamesAndFilesTests`) and the CSV (`CsvTests`).
- The summary (`SummaryTests`, `PlanSummaryTests`) and what happens while it runs (`RunningTests`): the warning, the
  progress, `--verbose`, and runs that outgrow decimals or memory or are stopped, each writing nothing.
- The bands (`BandsTests`): every refusal, the columns and their names for every engine and the plan's milestones, a
  debt turned over, the same run as without the flag for the standard bands, the summary with one, two, three and six
  bands, the warning of a file wider than a spreadsheet, the settings file without them, and their help.
- Choosing columns (`ColumnsTests`): the columns kept and dropped in every kind of table, cell for cell against the run
  without the flags, in any case and in the order named, standard output, every column of six runs named without a
  word, what's said before the run, tables left empty, the raw files in the run's style with their names and paths, the
  refusals, the width of a percentiles file, and the help.

`TestSupport/Expected.cs` works out what the tests expect without the program, and `CsvTable` and `Cells` read a file
back and compare it with the report. The Runner's optional limits are tested in `tests/InterestEngine.Runner.Tests`
(`SettingsLimitsTests`).
