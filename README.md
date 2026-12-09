# InterestEngine

**What could your money do over the years?** InterestEngine works out savings, loans, mortgages and pensions over
time — with the taxes on them — and puts them together into a plan for a whole household, month by month. It is a C#
library (.NET 10), with a website on top of it that does all its arithmetic in your own browser, and a command-line
program that writes it all to CSV files.

It began as a few small calculations out of curiosity about questions like *what does saving a little more each month
do over thirty years?*, *is a private pension really worth it?* and *what happens to a mortgage when the rate goes up
after ten years?*, and grew into something that can work out a whole household with its taxes. It is a hobby project,
and what it shows is speculation about the future — **not financial advice**; see
[A word of warning](#a-word-of-warning).

## What it can work out

- **Savings and investments** — a pot with contributions and withdrawals, at a steady return or an uncertain one, and
  what the tax on capital does to it.
- **A loan** — with a term or with a fixed monthly payment: a personal loan, a revolving credit.
- **A mortgage**, Dutch style — one or more loan parts (*leningdelen*) repaid as an annuity, linearly or
  interest-only; fixed-rate periods (*rentevaste periodes*) that end and are fixed again at a follow-up rate; extra
  repayments; the value of the home and the equity above the debt (*overwaarde*); and the mortgage interest deduction
  (*hypotheekrenteaftrek*) with the imputed rent (*eigenwoningforfait*).
- **A pension** — a *lijfrente*: what paying into one does next to investing the same money yourself, with the tax
  treatment of both, while you build it up and while it pays out.
- **A household plan** — all of the above at once, with income and spending, goals and milestones ("when could I stop
  working?"), rules that move money between pots, and the household's taxes settled year by year.
- **The taxes on all of it** — income tax with its social contributions, deductions and credits (box 1), the own
  home, and the tax on capital (box 3) with the debts that lower it, for one taxpayer or for two fiscal partners.

## What makes the numbers worth looking at

- **A range instead of one guess.** Give a rate as a range rather than a number, and a calculation runs four
  scenarios — the worst run of years, the best, the average — plus a thousand random runs, which give percentiles: in
  half of the futures you end up with more than *this*.
- **Tomorrow's money and today's.** Every amount comes back twice, nominal (euros of the moment) and real (what it
  buys in today's money), so inflation is part of every calculation instead of an afterthought.
- **Real tax rules.** Ready-made tax systems for the 21 countries that use the euro and for the EU's own staff, year
  by year, as far back as their figures go — or write your own on the website's Settings page.
- **Rates taken from history.** Inflation since 1999 and interest rates since 2003, per country, from Eurostat and
  the ECB, so the range you calculate with can come from what actually happened rather than a hunch.
- **Arithmetic you can check.** Everything in `decimal`, period by period, every engine checked against
  independently written oracles and against published tax examples, in a test suite of a few thousand tests. The code
  is public precisely so you can see how a number came about.

## The website

`InterestEngine.Web` is a Blazor WebAssembly site — a handful of static files, with every calculation running in the
visitor's own browser, so **nothing you type ever leaves your device**. It has the four calculators and the plan
builder, charts of the whole range of outcomes, English and Dutch, a light and a dark theme, and it remembers your
settings on your own machine.

Every change on `main` that passes CI is built into a small container image that serves those files, and deployed
(see [Deploying](docs/web.md#deploying)). To run it yourself:

```bash
dotnet run --project src/InterestEngine.Web
```

and open <http://localhost:5280>. Or run the image the server runs, with `docker compose up --build`, on
<http://localhost:8080>.

## The command line

`interestengine` runs the same engines in a terminal and writes every month or year to CSV files, for a spreadsheet
or a script of your own, with a short summary on the screen:

```bash
interestengine savings 10000 5% 30 --contribution 200
interestengine mortgage 350000 4% --tax nl --income 65000 --home-value 400000
interestengine plan my-plan.json -o results
```

A plan comes from the website: its Export page writes a settings file, and a share link works too. Every engine also
starts from the website's example with `--example`. `interestengine help` explains every engine, flag and column,
and [docs/console.md](docs/console.md) what the program does, and why.

It is one program per platform, with nothing to install. Download the archive for yours from the
[newest release](https://github.com/Loiiise/InterestEngine/releases/latest), unpack it, and run the program in the
folder:

| Platform | Download |
|---|---|
| Linux, Intel/AMD | [interestengine-linux-x64.tar.gz](https://github.com/Loiiise/InterestEngine/releases/latest/download/interestengine-linux-x64.tar.gz) |
| Linux, Arm | [interestengine-linux-arm64.tar.gz](https://github.com/Loiiise/InterestEngine/releases/latest/download/interestengine-linux-arm64.tar.gz) |
| Windows, Intel/AMD | [interestengine-win-x64.zip](https://github.com/Loiiise/InterestEngine/releases/latest/download/interestengine-win-x64.zip) |
| Windows, Arm | [interestengine-win-arm64.zip](https://github.com/Loiiise/InterestEngine/releases/latest/download/interestengine-win-arm64.zip) |
| macOS, Apple silicon | [interestengine-osx-arm64.tar.gz](https://github.com/Loiiise/InterestEngine/releases/latest/download/interestengine-osx-arm64.tar.gz) |
| macOS, Intel | [interestengine-osx-x64.tar.gz](https://github.com/Loiiise/InterestEngine/releases/latest/download/interestengine-osx-x64.tar.gz) |

```bash
tar -xzf interestengine-linux-x64.tar.gz
./interestengine/interestengine --version
```

On Linux it needs glibc 2.34 or newer: Ubuntu 22.04, Debian 12, RHEL 9 and later. Two things to know:

- **The programs aren't signed**, as that takes a paid certificate per platform. So macOS asks before it runs one
  downloaded in a browser (`xattr -d com.apple.quarantine interestengine` lifts that), and Windows SmartScreen asks
  once: choose "More info", then "Run anyway".
- **A download can be checked.** Every release has a `SHA256SUMS` file: `sha256sum -c SHA256SUMS --ignore-missing`
  checks the archives next to it. Every archive also has a build provenance attestation: `gh attestation verify
  interestengine-linux-x64.tar.gz --repo Loiiise/InterestEngine` shows it was built by this repository's release
  workflow, from the commit of its tag.

To build it yourself, `dotnet run --project src/InterestEngine.ConsoleApp -- savings 10000 5% 30` runs it from the
code, and `dotnet publish src/InterestEngine.ConsoleApp -c Release -r linux-x64` compiles the native program for a
platform.

## Using the library

Each engine works the same way: build its options, pick a calculator, and ask it for the periods.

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
```

The projects, each usable on its own: `Core` (the engine contract, rates, scenarios), `Tax`, `CompoundInterest`,
`Loan`, `Mortgage`, `Pension`, `Plan` (all of them together), `Data` (the ready-made tax systems and the rate
history), `Runner` (what a front end needs between its settings and the engines), `Web` and `ConsoleApp`.

## Building and testing

The SDK is pinned to .NET 10 in `global.json`.

```bash
dotnet build InterestEngine.slnx
dotnet test --solution InterestEngine.slnx
```

## The documentation

`docs/` explains what every part does and *why*, with the Dutch term in parentheses where there is one. Start at
[docs/README.md](docs/README.md): it lists every page, the concepts the whole library shares, and a first example.
The XML documentation comments on every public member are the reference for details.

## A word of warning

This exists because speculating about these numbers is interesting, not because it knows your future. Every figure it
shows rests on the assumptions you typed in and on tax rules as they stand today. **It is not financial, tax or legal
advice, and it is neither a guarantee nor an indication of what will actually happen.** For decisions that matter,
talk to someone qualified, and check any tax figure against your own tax authority.

## The data

The tax rules and the rate history in `src/InterestEngine.Data` come from published law, official tables and the
statistics of Eurostat and the ECB. Every file names its own sources; [DATA-SOURCES.md](DATA-SOURCES.md) says where
each part comes from, what those sources allow, and what to credit if you reuse the figures.

## License

[MIT](LICENSE) — use it, change it, build on it, commercially too; keep the copyright notice, and expect no warranty.
The data has conditions of its own, which [DATA-SOURCES.md](DATA-SOURCES.md) sets out.

Made by Locorp as a hobby project; other projects, and how to get in touch, are on [locorp.nl](https://locorp.nl).
