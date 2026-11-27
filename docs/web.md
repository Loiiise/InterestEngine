# InterestEngine.Web

The website: a static Blazor WebAssembly site that runs every calculation in the visitor's own browser. There's no
server code, so `dotnet publish` writes plain files that any static host can serve, and nothing anyone types ever
leaves their device. It has six pages: Home, the four engines (compound interest, mortgage, pension and loan) and the
plan.

The site holds no financial logic of its own. Everything that can go wrong without a browser lives in
`InterestEngine.Runner` (see [runner.md](runner.md)): the settings, their checks, the calculations and the reports.
The site edits those settings, shows their problems in the visitor's language, starts the calculations and draws the
reports.

## Running it

```bash
dotnet run --project src/InterestEngine.Web
```

The site is then on `http://localhost:5280`. A debug build runs the engines in the interpreter, which is many times
slower than the published site: a thousand futures can take minutes instead of seconds.

To build what gets deployed:

```bash
dotnet publish src/InterestEngine.Web -c Release -o published
```

`published/wwwroot` is the whole site. The publish compiles the engines ahead of time (AOT) to WebAssembly, so they
run at 1.4–2× their native time instead of 10–16× in the interpreter. That needs the `wasm-tools` workload
(`dotnet workload install wasm-tools`) and takes a few minutes. The workload belongs to the SDK that installs it, so
`global.json` pins the .NET 10 SDK: where a newer SDK is installed as well, a CI runner for example, it would
otherwise be picked and ask for the WebAssembly tools of its own band (`wasm-tools-net10`), though every project
targets net10.0. CI installs it and publishes the site in its Release job, because only a publish trims and compiles
ahead of time, so only a publish shows that what gets deployed is sound.

## The pages

Every engine page has the same anatomy:

- **A header** with the engine's icon, one plain sentence on what it's for, and "How does this work?", which folds out
  a few bullets.
- **The settings**, in two layers. "Your situation" holds the essentials anyone can fill in, with the page's worked
  example as the defaults. "Advanced settings" are folded away, with a summary line that says what they're set to, so
  the assumptions are visible without opening them: what the rates vary by, how prices rise, what grows with them,
  what is taxed and how many random futures, joined with "·" and worded the same on every page (`Summaries`). Opened,
  they stand in groups under a heading each, named by what the page has to assume: compound interest asks about the
  ups and downs, prices, taxes and the details; a mortgage about the loan, what happens after the fixed period, the
  home and prices; a pension about when you retire. A rate is asked as an expected rate in the essentials, and how
  much it varies under Advanced; together they make the engine's range (a `RateSetting`).
- **The results**, which only appear after Calculate. Their header stays in view and holds the button, the time
  estimate and the progress. After a calculation, changing a setting doesn't recalculate: the results dim, a line says
  they belong to the previous settings, and the button says Recalculate.
- **The first disclaimer** at the foot of every page. The second sits at the foot of the menu.

The menu is always in view whole: it's as tall as the window and stays put while a long page scrolls. In a short
window, such as a small laptop's, its spacing tightens so all of it still fits, and only in a shorter one still does it
scroll on its own. On a phone it becomes a top bar that stays in view, with a drawer as tall as the window.

The results are one sentence with the main outcome, three or four tiles, a chart card with tabs, and a table: each
chart's accessible twin, which can be downloaded as CSV. "In today's money" shows every amount in money of the first
year. A plan starts in today's money, since over forty years nominal amounts say little.

**Random futures are optional.** With a range, a page shows three cases unless asked for more: the *expected* case,
with every rate in the middle of its range, between the *worst* and the *best case*, with every rate at its edge every
single year. That's quick on any device. "Try random futures" under Advanced turns on the random runs, with a few
lines on what they add; so does "Turn on random futures" in the note under a chart without them, which says how rarely
the edges are reached. With random futures the results speak of what's *most likely*, and of the likely and the wide
range across the futures. The pages word and draw the three kinds alike (`Spread`, `SpreadText`): one outcome with fixed
rates, the cases, or the futures.

**The plan builder** edits a `PlanSettings` in sections: the basics, the household and its taxes, income and spending,
accounts, homes, milestones (in order), and where the money goes (the rules, in order, and the withdrawals). The basics
carry the same "Advanced settings" fold as an engine page, with prices, the plan's currency, the random futures and
their seed behind its summary line. Each item is a one-line summary that opens into its editor, with its essentials
first and the rest under "More options". Pickers only offer what's valid: a rule saves into a pot, a "not before" offers
only earlier milestones. Removing an item that others use asks first and lists them (`PlanSettings.UsesOf`), and then
takes out what can't stay without it (`PlanSettings.Remove`). The rail beside the builder holds Calculate with its
estimate first, so it's always in reach, then the checks, then the plan written out in words, generated from the
settings so you can check it says what you meant. The Results tab stays empty until you calculate.

## How a calculation runs

1. **Checks.** The page checks its settings on every change (`Check()`), and every field shows its own problem by the
   setting's path. While a setting has a problem, Calculate is disabled. Anything an engine still rejects shows as an
   error card with the engine's own (English) message.
2. **Calculate.** The page calls its runner (`…Runner.RunAsync`) with a progress sink. The runner hands control back to
   the browser between runs, about every 40 ms, so the page keeps drawing, the progress bar moves and Cancel responds.
   Provisional results fill in and sharpen while the runs come in ("based on 240 of 1,000 futures").
3. **Results.** The finished report replaces the provisional one. A page compares the report's snapshot with the
   current settings to tell whether the results are still up to date.

The calculation state is a `Calculation<TSettings, TReport>`, shared by the results panel and the plan's rail: it runs
only when asked, can be cancelled, keeps the last report, and says whether that report still belongs to the settings.

**The estimate.** Before you press Calculate, the results header says how long it will take on this device
(`RunEstimate`). Up to 15 seconds that's all; up to 90 an amber note says it may take a while; above that a red note
suggests running it on your own computer. It is only as good as what it knows of the device (`DeviceSpeed`):

- **A first measurement.** The first estimate measures this device with a short sample of random futures, about 60
  milliseconds of them (`RunEstimate.MeasureDevice`), so even a first visit gets an estimate that fits. A development
  build runs some hundred times slower than the published site, and its estimates follow.
- **Learning.** Every calculation with random futures that ran a quarter of a second or more measures the device again,
  a cancelled one by the futures it finished. A calculation without them doesn't: a period of the three cases costs less
  than one of a random future, so it would make the next long estimate too short.
- **Only in sight.** A browser slows a hidden page down, so a calculation teaches nothing when the page went out of
  sight while it ran, behind another tab for example.

## Remembering

Every page remembers its settings in the browser's own storage (`localStorage`), as the versioned JSON of `RunnerJson`,
random futures on or off included, and "Reset to example" puts the example back. Results are never remembered: a
returning visitor finds their numbers filled in and the page waiting for Calculate. Settings that can't be read, such as
JSON written by a later version, give the example. The language, the theme and the device factor are remembered the same
way. A browser may refuse storage, in a private window for example; the site then works on and simply doesn't remember.

## Languages

- **English and Dutch.** On the first visit the site takes the first of the browser's preferred languages
  (`navigator.languages`) that it has, and English when there's none. The choice at the foot of the menu is remembered
  and wins from then on.
- **Before the runtime starts.** The runtime runs in one culture from start to end, so `index.html` works the language
  out first and starts Blazor in it (`Blazor.start({ applicationCulture })`). It also sets `<html lang>` and
  translates the few words on the loading screen. A new choice therefore reloads the site.
- **Short strings** use `IStringLocalizer<UiText>` with English as the key language: the code holds the English text,
  and `UiText.nl.resx` the Dutch. A missing translation shows readable English. Resource names don't tell case apart,
  so where a text is needed with a lowercase first letter ("interest" next to "Interest"), the code takes the
  capitalized key and lowers its first letter (`ToLowerFirst`).
- **Long texts** (the main page, "How does this work?", the disclaimers) use named keys in `ContentText.resx` and
  `ContentText.nl.resx`. A few hold a little markup, such as a link or a Dutch term in italics.
- **Messages for the checks** are written here (`IssueText`), from the issue's rule and limit: the Runner names the
  setting and the rule only.
- **Numbers follow the language:** €1,234.56 in English, € 1.234,56 in Dutch (`Formats`). In English, the Dutch terms
  stay in parentheses, as in these docs.

A new language is an entry in `UiLanguage.Supported` and in the list in `index.html`, and two resource files.

## Light and dark

All colors are tokens in `app.css`, with a light set on `:root` and a dark set on `:root[data-theme="dark"]`. A few
lines in `index.html` set the theme before anything is drawn (the stored choice, or else the device's own setting), so
a dark page doesn't flash white while the site loads. The switch at the foot of the menu changes and remembers it.
Dark isn't light turned upside down: the surfaces are deep teal-greys, the accent turns lighter, and shadows mostly
give way to hairlines.

## Charts

The charts are SVG drawn by one Razor component (`BandChart`): bands, lines, stacked bars and markers on one y axis,
with a crosshair and a tooltip that show every value at the point under the pointer. They use the theme's color
tokens, so they follow light and dark without being drawn again, and need no JavaScript: the pointer is followed by an
invisible slice per point. Bands carry plain names: *most likely* for the median, *likely range* for half of the
futures, and *wide range* for 8 in 10. The extremes (the worst or best rate every year) hide behind a checkbox there,
as they lie far outside every future. Without random futures there is one band, from the worst to the best case,
around the expected line. A legend is there whenever a chart has two series or more.

## Left out

- The deploy: the Dockerfile, the Caddyfile and the workflow that publishes to the server come as a step of their own.
- The Inter font isn't bundled yet; the site falls back on the system font. Bundling it means adding its files under
  `wwwroot/fonts` and a `@font-face` in `app.css`.
- An account's own engine table in the plan's results: the table shows each account's balance, not its engine's
  figures.
- Spreading the runs over Web Workers. The runs don't depend on each other, so they could be, without changing a number.
- Import and export of settings: the JSON is ready, the buttons aren't.
- Historical data, other currencies and tax rules of one's own: they wait for the engines and the Runner.

## Where to look in the code

`src/InterestEngine.Web/`:

| Location | What's there |
|---|---|
| `Program.cs`, `App.razor`, `_Imports.razor` | Startup, routing and the shared usings. |
| `Layout/MainLayout.razor` | The menu (with the theme switch, the language choice and the second disclaimer), the phone's top bar and drawer, and the first disclaimer. |
| `Pages/Home.razor`, `Pillar.razor`, `EngineCard.razor` | The main page. |
| `Pages/Engines/` | The four engine pages and their results, `EnginePageBase` (remembering, checking, resetting, turning random futures on), `Paths` (which path a table shows), `Spread` and `SpreadText` (a figure's value and range, and how they're drawn and worded, for fixed rates, the three cases or the futures) and `Summaries` (the summary lines under Advanced). |
| `Pages/Plan/` | The plan builder: `PlanPage`, the item and its editors, the moment and pot pickers, `PlanRail`, `PlanWords` (the plan in words), `PlanText` (summaries, item names, "used by") and `PlanResults`. |
| `Components/` | The page header, the settings card and its groups, the form fields (`Components/Forms`, random futures in `ScenarioFields`), and the results: `Calculation`, `ResultsPanel`, the estimate, `BandChart`, tiles, tables and the note under a chart without random futures (`CasesNote`) (`Components/Results`). |
| `Formatting/` | `Formats` (amounts, rates, months), `IssueText` (the check messages) and `FieldUnit`. |
| `Localization/` | The languages, the marker classes of the resource files, and `TextCasing`. |
| `Browser/` | Storage, the theme, the language, the remembered settings and the device factor (`DeviceSpeed`). |
| `Resources/Localization/` | `UiText.nl.resx`, `ContentText.resx` and `ContentText.nl.resx`. |
| `wwwroot/` | `index.html` (theme and language before the runtime starts), `css/app.css`, `js/site.js` and the logos under `img/logo`. |

The site isn't unit-tested: what can go wrong without a browser is tested in `tests/InterestEngine.Runner.Tests`, and
the site itself is checked in the browser, page by page, in both languages, both themes and at phone width.
