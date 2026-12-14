using System.Reflection;
using System.Text;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The help texts: the overview, an engine's help with its values and every flag it takes, a flag's own help (for every
/// engine that takes it, or for one), and the files and columns, which come with the help of <c>--output</c>.
/// </summary>
internal static class Help
{
    private const int LabelWidth = 12;

    private const string Files =
        "The files\n" +
        "\n" +
        "Each run writes its tables as CSV files in the current folder, or the folder -o names, named with the time it " +
        "started and the program: 2026-12-07-1432-interestengine-loan.csv, with --name in the engine's place. A second " +
        "run in the same minute takes the next number (2026-12-07-1432-2-interestengine-loan.csv), so no run replaces a " +
        "file unless --no-prefix asks for short names. --run-folder puts a run's files in a folder of their own.\n" +
        "\n" +
        "  <name>.csv               the expected path: every rate in the middle of its range\n" +
        "  <name>-minimum.csv       with a range, the minimum scenario: the rates at the bottom of\n" +
        "                           their ranges and inflation at the top\n" +
        "  <name>-maximum.csv       with a range, the maximum scenario: the other way round\n" +
        "  <name>-parts.csv         with --part, the mortgage's loan parts, a row per part per month\n" +
        "                           (part 1 is the main part), and with a range -parts-minimum.csv\n" +
        "                           and -parts-maximum.csv\n" +
        "  <name>-accounts.csv      the plan's accounts, a row per account per month, and with a range\n" +
        "                           -accounts-minimum.csv and -accounts-maximum.csv\n" +
        "  <name>-taxes.csv         a taxed plan's taxes, a row per year, with the same twins\n" +
        "  <name>-milestones.csv    the plan's milestones, a row each: the month it's reached in each\n" +
        "                           scenario, and with --runs how often and when in the futures\n" +
        "  <name>-percentiles.csv   with --runs, the median and the bands of the main figures over\n" +
        "                           the random futures, at every year end (every period of a short\n" +
        "                           calculation): closing_balance_p10_0 to closing_balance_p90_0, or\n" +
        "                           the bands --bands picks\n" +
        "  <name>_raw.csv           with --save-raw-output, each table again with every column, next\n" +
        "                           to it: <name>-accounts_raw.csv and so on (see Choosing columns)\n" +
        "  <name>-settings.json     with --save-settings, the settings that ran, as a website\n" +
        "                           settings file\n" +
        "  <name>-summary.txt       with --save-summary, the summary, with the command and when it ran\n" +
        "\n" +
        "-o - writes the expected table to standard output instead, and the summary to standard error.\n" +
        "\n" +
        "The columns\n" +
        "\n" +
        "  period          the month of the calculation, from 1, or the year for a yearly table\n" +
        "  year, month     the calendar year and month; a yearly table has no month\n" +
        "  currency        the currency of the amounts: EUR\n" +
        "  opening_balance, adjustment, interest, closing_balance, total_adjustments, total_interest\n" +
        "                  the money every engine has: what's there at the start of the period, what\n" +
        "                  goes in or comes out, the interest, what's there at the end, and the totals\n" +
        "  then the engine's own:\n" +
        "    compound-interest  contribution; with a withdrawal shortfall and planned_contribution;\n" +
        "                       taxed, tax, total_tax and deferred_tax\n" +
        "    loan               payment, repayment, total_payments and total_repayments\n" +
        "    mortgage           the loan's, and deductible_interest; with --home-value home_value and\n" +
        "                       equity; taxed, imputed_rent, excess_imputed_rent_deduction, tax_benefit,\n" +
        "                       net_payment, total_tax_benefit and total_net_payments\n" +
        "    pension            contribution, payout, total_contributions and total_payouts; taxed, the\n" +
        "                       taxes (deducted_contribution to total_net_payouts), advantage, and the\n" +
        "                       money invested instead, with alternative_ before its labels\n" +
        "    plan               income, expenses, taxes, home_value and the cash (cash_opening_balance\n" +
        "                       to cash_closing_balance); the balance is net worth, and the milestones\n" +
        "                       reached that month come last, split by |\n" +
        "  interest_rate   the interest rate of the period\n" +
        "  inflation_rate, real_interest_rate, price_index\n" +
        "                  with --inflation: the period's inflation, the rate on top of it, and how much\n" +
        "                  prices rose since the start (1.104 is 10.4% higher)\n" +
        "  <column>_real   with --inflation, every money column again in today's money\n" +
        "\n" +
        "Amounts are written to cents and rates to eight decimals, rounded once, with a '.' and no thousands separator " +
        "(--decimal , for a comma, --exact for every digit), and fields split by ; (--separator). --yearly adds up a " +
        "monthly table per year. --negative-debt writes a loan's or mortgage's debt below zero, as the plan does.\n" +
        "\n" +
        "Choosing columns\n" +
        "\n" +
        "--columns writes only the columns it names, in the order named, and --drop-columns every column but those, in the " +
        "table's own order: --columns period closing_balance. The names are the labels above, in any case, split by " +
        "spaces, and the list ends at the next flag. Every table a run writes keeps the named columns it has, the table " +
        "-o - writes included; a table left without any is written empty. A name no table of the run has, or one named " +
        "twice, is said before the run starts. --save-raw-output writes every table whole as well, next to the one with " +
        "the columns picked: <name>_raw.csv next to <name>.csv, and so on for every table.";

    /// <summary>What <c>help settings</c> and <c>help --settings</c> add to the flag's help: settings files and tax rules.</summary>
    private const string SettingsFiles =
        "Settings files\n" +
        "\n" +
        "A settings file is the one the website's Export page writes: the shared settings (the start year and the random " +
        "futures), a list of inflation settings, a list of tax settings, and a list of engines of each kind, every one with " +
        "a name of its own, like Mortgage 2. Each engine names the inflation setting and the tax setting it uses. A command " +
        "imports the file over the website's own settings, the way the Export page imports it, so a file made on the " +
        "website runs here unchanged. Its name doesn't matter: its contents do.\n" +
        "\n" +
        "  --settings my-settings.json   a file, read from the folder the command runs in\n" +
        "  --settings '<link>'           a share link: the settings are in the link itself, after\n" +
        "                                #settings=, so nothing is fetched; quote it, as a shell reads\n" +
        "                                # and & its own way\n" +
        "  --settings -                  the file from standard input:\n" +
        "                                cat my-plan.json | interestengine plan -\n" +
        "\n" +
        "An engine command runs the first engine of its kind in the file, and says so when there are more; " +
        "--engine-settings picks others by name, or all of them. interestengine from-settings my-settings.json runs every " +
        "engine in the file. Each engine runs with its own tax and inflation setting, unless --tax-settings or " +
        "--inflation-settings picks others: every engine then runs under every setting picked, one run after another, " +
        "each with files of its own. A file without an engine of the command's kind is refused, never run with the " +
        "example in its place. A file without the shared settings takes the website's. Values and flags change what the " +
        "file says, in every run.\n" +
        "\n" +
        "A file that can't be used stops the command with exit code 3: one that isn't a settings file, was made by a newer " +
        "version of the website, is too large, or has an item that a run needs and that can't be read. An engine that " +
        "names no tax or inflation setting the file has stops it with exit code 1, unless a flag gives it one. A settings " +
        "issue in a file names its place in it, like engines.plan[0].accounts[1].interestRate.maximum. A file of version " +
        "1, with a page per engine, still runs.\n" +
        "\n" +
        "--save-settings writes what a command ran as such a file, with the engines that ran and the settings they ran " +
        "with: the Export page imports it, and --settings and from-settings read it again. --example starts from the " +
        "website's examples instead, with the website's shared settings.\n" +
        "\n" +
        "Tax rules\n" +
        "\n" +
        "--tax picks a country's rules from the figures the website has, by its two-letter code or its name, and its " +
        "newest year unless one follows: nl, netherlands, nl:2025, de, european-union or eu. It wins over the tax setting " +
        "of every run. --tax none takes the taxes off a file or the example. Rules of your own, made on the website's " +
        "Settings page, come with a settings file as a tax setting.";

    /// <summary>How <c>from-settings</c> is explained: what it runs, and how the flags pick.</summary>
    private const string FromSettingsAbout =
        "Runs what a settings file holds: every engine in it, each with the tax and inflation setting it names, one run " +
        "after another. --engine-settings picks engines by name, and --tax-settings and --inflation-settings run them under " +
        "settings of the file's other than their own, every combination: engine by engine, then tax setting, then " +
        "inflation setting. The file is the one the website's Export page writes, a share link, or - for standard input; " +
        "--example runs the website's examples.";

    /// <summary>The program's version: its release and the start of its commit, like 1.0.0+3f2a9c1.</summary>
    public static string Version
    {
        get
        {
            var version = typeof(Help).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? "0.0.0-dev";
            var plus = version.IndexOf('+', StringComparison.Ordinal);
            return plus < 0 || version.Length - plus - 1 <= 7 ? version : version[..(plus + 8)];
        }
    }

    /// <summary>The program's release, like 1.0.0, without its commit.</summary>
    public static string Release => Version.Split('+')[0];

    /// <summary>The help a command asks for.</summary>
    /// <exception cref="UsageException">A word names no engine or flag, or a flag the engine doesn't take.</exception>
    public static string For(IReadOnlyList<string> words)
    {
        EngineInfo? engine = null;
        Flag? flag = null;
        var fromSettings = false;
        foreach (var word in words)
        {
            if (engine is null && !fromSettings && string.Equals(word, SettingsCommand.Word, StringComparison.OrdinalIgnoreCase))
            {
                fromSettings = true;
            }
            else if (engine is null && !fromSettings && Engines.Find(word) is { } named)
            {
                engine = named;
            }
            else if (flag is null && Flags.FindForHelp(word) is { } found)
            {
                flag = found;
            }
            else
            {
                throw Unknown(word);
            }
        }

        if (flag is not null)
        {
            if (fromSettings && !SettingsCommand.Takes(flag))
            {
                throw new UsageException(
                    $"{flag.Name} isn't a flag of {SettingsCommand.Word}: it's a flag of {KindWords.The(flag.Engines)}, and " +
                    $"{SettingsCommand.Word} runs every kind. 'interestengine help {SettingsCommand.Word}' lists its flags.");
            }

            if (engine is not null && !flag.IsFor(engine.Kind))
            {
                throw new UsageException(
                    $"{flag.Name} isn't a flag of {engine.Name}: {Names.And(flag.Engines.Select(kind => Engines.Of(kind).Name))} " +
                    $"{(flag.Engines.Count() == 1 ? "takes" : "take")} it. 'interestengine help {engine.Name}' lists its flags.");
            }

            return Of(flag, engine);
        }

        return fromSettings ? FromSettings() : engine is null ? Overview() : Of(engine);
    }

    /// <summary>The overview: what the program does, the engines, examples and where to read more.</summary>
    public static string Overview()
    {
        var text = new StringBuilder();
        text.Append("InterestEngine ").Append(Release).Append(": personal finances over time, the Dutch way, written to CSV files.\n\n");
        text.Append("Usage:  interestengine <engine> <values> [flags]\n");
        text.Append("        ").Append(SettingsCommand.Usage).Append(" [flags]\n");
        text.Append("        interestengine help [<engine>] [<flag>]\n");
        text.Append("        interestengine help output | settings\n\n");
        text.Append("Engines:\n");
        foreach (var engine in Engines.All)
        {
            var about = engine.Alias is { } alias ? $"{engine.Summary} (also: {alias})" : engine.Summary;
            text.Append("  ").Append(engine.Name.PadRight(18)).Append(about).Append('\n');
            text.Append(' ', 20).Append(engine.Usage).Append('\n');
        }

        text.Append("  ").Append(SettingsCommand.Word.PadRight(18)).Append("every engine of a settings file, or those it picks\n");
        text.Append(' ', 20).Append(SettingsCommand.Usage).Append('\n');

        text.Append("\nExamples:\n");
        text.Append("  interestengine savings 10000 5% 30 --contribution 200\n");
        text.Append("  interestengine mortgage 350_000 4% --fixed-period 10y --follow-up-rate 3%..6% --runs 1000\n");
        text.Append("  interestengine pension 5000 2%..8% 25 20 --tax nl --salary 60000\n");
        text.Append("  interestengine plan my-plan.json -o results\n");
        text.Append("  interestengine from-settings my-settings.json --tax-settings all\n\n");
        text.Append("Each run writes CSV files in the current folder, named with the time it started, such as\n");
        text.Append("2026-12-07-1432-interestengine-loan.csv, and a summary on the screen.\n");
        text.Append("'interestengine help <engine>' lists its flags, 'interestengine help <flag>' explains one,\n");
        text.Append("'interestengine help output' explains the files and columns, and 'interestengine help settings'\n");
        text.Append("the website's settings files.\n");
        text.Append('\n');
        Paragraph(text, Words.Disclaimer);
        return text.ToString();
    }

    /// <summary>An engine's help: how its command is written, what it calculates, its values and every flag it takes.</summary>
    public static string Of(EngineInfo engine)
    {
        var text = new StringBuilder();
        text.Append(engine.Usage).Append("\n\n");
        Paragraph(text, engine.About);
        text.Append("\nValues, by their position or by their flag:\n");
        var width = engine.Values.Max(value => value.Placeholder.Length + value.Flag.Length + 2) + 3;
        foreach (var value in engine.Values)
        {
            Entry(text, $"{value.Placeholder}, {value.Flag}", value.About, width);
        }

        List(text, $"Flags of {engine.Name}:", OwnFlags(engine), engine.Kind);
        List(text, "Every engine:", Flags.Of(engine.Kind, FlagGroup.EveryEngine), engine.Kind);
        List(text, "Files and the screen:", Flags.Of(engine.Kind, FlagGroup.Output), engine.Kind);
        text.Append("\nExample:\n  ").Append(engine.Example).Append("\n\n");
        Paragraph(
            text,
            $"'interestengine help <flag>' explains a flag, like 'interestengine help {engine.Name} " +
            $"{OwnFlags(engine).First().Name}'; 'interestengine help output' explains the files and columns.");
        text.Append('\n');
        Paragraph(text, Words.Disclaimer);
        return text.ToString();
    }

    /// <summary>
    /// The help of <c>from-settings</c>: how it's written, what it runs, and the flags it takes: those every engine takes,
    /// <c>--tax</c>, and those about the files and the screen.
    /// </summary>
    public static string FromSettings()
    {
        var text = new StringBuilder();
        text.Append(SettingsCommand.Usage).Append(" [flags]\n");
        text.Append("interestengine from-settings --example [flags]\n\n");
        Paragraph(text, FromSettingsAbout);
        text.Append("\nThe settings file, by its position or by its flag:\n");
        Entry(text, "<settings file or link>, --settings", "a website settings file, a share link, or - for standard input", 40);
        var every = Flags.All.Where(flag => flag.Group == FlagGroup.EveryEngine && flag.Name != "--settings").ToList();
        List(text, "Every engine:", every, EngineKind.CompoundInterest);
        text.Append("\nTaxes:\n");
        Entry(text, "--tax <country>[:<year>]", "a country's rules for every run that pays taxes, over its tax setting; none takes them off", 32);
        List(text, "Files and the screen:", Flags.All.Where(flag => flag.Group == FlagGroup.Output), EngineKind.CompoundInterest);
        text.Append('\n');
        Paragraph(
            text,
            "An engine's own flag, like --amount, counts for some kinds only: run that engine with it, like " +
            "interestengine mortgage -s my-settings.json --engine-settings Mortgage --amount 300000. A flag every engine takes " +
            "changes every run it counts in; a run it doesn't count in runs without it, and that's said before the runs start.");
        text.Append('\n');
        Paragraph(
            text,
            "With more than one run, the runs are listed first with the time each takes, every one is checked before the " +
            "first calculates, and each run's files are named after its engine, and after its tax and inflation setting when " +
            "more than one is picked: 2026-12-07-1432-interestengine-mortgage-2-germany-2025.csv. --save-summary and " +
            "--save-settings write one file for the whole command. Ctrl+C keeps the runs that are done.");
        text.Append("\nExamples:\n");
        text.Append("  interestengine from-settings my-settings.json\n");
        text.Append("  interestengine from-settings my-settings.json --engine-settings Mortgage 'Mortgage 2' --tax-settings all\n");
        text.Append("  interestengine from-settings my-settings.json --inflation-settings all --runs 2000 -o results --run-folder\n");
        text.Append("  interestengine from-settings --example\n\n");
        Paragraph(text, "'interestengine help settings' explains the settings files, and 'interestengine help output' the files and columns.");
        text.Append('\n');
        Paragraph(text, Words.Disclaimer);
        return text.ToString();
    }

    /// <summary>
    /// A flag's help: what it does, how to write its value, its default, what it needs and works with, what it writes,
    /// and examples. A flag that means something else per engine explains each, unless an engine is named.
    /// </summary>
    public static string Of(Flag flag, EngineInfo? engine)
    {
        var uses = engine is null ? flag.Uses : [flag.UseFor(engine.Kind)!];
        var engines = engine is null ? flag.Engines.ToList() : [engine.Kind];
        var text = new StringBuilder();
        var samePlaceholder = uses.Select(use => use.Placeholder).Distinct().Count() == 1;
        var name = flag.Short is { } shortName ? $"{flag.Name}, {shortName}" : flag.Name;
        var head = samePlaceholder && uses[0].Placeholder.Length > 0 ? $"{name} {uses[0].Placeholder}" : name;
        var where = EnginesText(engines) + (flag.Arity == FlagArity.Repeating ? ", can repeat" : "");
        text.Append(head).Append(' ', Math.Max(3, Words.Width - head.Length - where.Length)).Append(where).Append('\n');
        foreach (var use in uses)
        {
            text.Append('\n');
            var about = use.About;
            if (uses.Count > 1)
            {
                var forWhom = EnginesText(use.Engines);
                about = samePlaceholder ? $"For {forWhom}: {about}" : $"For {forWhom} ({flag.Name} {use.Placeholder}): {about}";
            }

            Paragraph(text, about);
            var fields = new List<(string Label, string Text)>
            {
                ("Value", use.Value),
                ("Default", use.Default),
                ("Needs", use.Needs),
                ("Works with", use.WorksWith),
                ("Writes", use.Writes),
            };
            if (fields.Any(field => field.Text.Length > 0))
            {
                text.Append('\n');
                foreach (var (label, value) in fields.Where(field => field.Text.Length > 0))
                {
                    var lines = Words.Wrap(value, Words.Width - LabelWidth, "").ToList();
                    text.Append(label.PadRight(LabelWidth)).Append(lines[0]).Append('\n');
                    foreach (var line in lines.Skip(1))
                    {
                        text.Append(' ', LabelWidth).Append(line).Append('\n');
                    }
                }
            }

            if (use.After.Length > 0)
            {
                text.Append('\n');
                Paragraph(text, use.After);
            }

            if (use.Examples.Count > 0)
            {
                text.Append('\n').Append(use.Examples.Count == 1 ? "Example:\n" : "Examples:\n");
                foreach (var example in use.Examples)
                {
                    text.Append("  ").Append(example).Append('\n');
                }
            }
        }

        if (flag.Name == "--output")
        {
            text.Append('\n');
            Paragraph(text, Files);
        }

        if (flag.Name == "--settings")
        {
            text.Append('\n');
            Paragraph(text, SettingsFiles);
            text.Append('\n');
            Paragraph(text, Words.Disclaimer);
        }

        return text.ToString();
    }

    /// <summary>
    /// An engine's own flags: those of one or some engines, and the flags of other engines' values that this engine takes
    /// as a flag, such as <c>--term</c> for the mortgage.
    /// </summary>
    private static IEnumerable<Flag> OwnFlags(EngineInfo engine) =>
        Flags.All.Where(flag =>
            flag.IsFor(engine.Kind)
            && (flag.Group == FlagGroup.Own || (flag.Group == FlagGroup.Value && engine.ValueOf(flag.Name) is null)));

    /// <summary>The engines a use is for: every engine, or their names.</summary>
    private static string EnginesText(IEnumerable<EngineKind> kinds)
    {
        var list = kinds.ToList();
        return Engines.All.All(engine => list.Contains(engine.Kind))
            ? "every engine"
            : string.Join(", ", Engines.All.Where(engine => list.Contains(engine.Kind)).Select(engine => engine.Name));
    }

    /// <summary>A list of flags with their value, what they do in a few words and their default.</summary>
    private static void List(StringBuilder text, string title, IEnumerable<Flag> flags, EngineKind engine)
    {
        text.Append('\n').Append(title).Append('\n');
        foreach (var flag in flags)
        {
            var use = flag.UseFor(engine)!;
            var name = flag.Short is { } shortName ? $"{shortName}, {flag.Name}" : flag.Name;
            var head = use.Placeholder.Length > 0 ? $"{name} {use.Placeholder}" : name;
            var about = use.Default.Length > 0 ? $"{use.Summary} (default {use.Default})" : use.Summary;
            Entry(text, head, about, 32);
        }
    }

    /// <summary>A term and its explanation, the explanation in a column, on the next line when the term is too long.</summary>
    private static void Entry(StringBuilder text, string term, string about, int column)
    {
        text.Append("  ").Append(term);
        var lines = Words.Wrap(about, Words.Width - column - 2, "").ToList();
        if (term.Length + 2 > column - 1)
        {
            text.Append('\n').Append(' ', column + 2);
        }
        else
        {
            text.Append(' ', column - term.Length);
        }

        text.Append(lines[0]).Append('\n');
        foreach (var line in lines.Skip(1))
        {
            text.Append(' ', column + 2).Append(line).Append('\n');
        }
    }

    /// <summary>A paragraph, wrapped, keeping the lines it breaks itself.</summary>
    private static void Paragraph(StringBuilder text, string paragraph)
    {
        foreach (var line in Words.Wrap(paragraph))
        {
            text.Append(line).Append('\n');
        }
    }

    private static UsageException Unknown(string word)
    {
        if (word.StartsWith('-'))
        {
            var spellings = Flags.All.SelectMany(flag => flag.Short is { } shortName ? new[] { flag.Name, shortName } : [flag.Name]);
            return new UsageException(
                $"Unknown flag '{word}'.{Suggestions.DidYouMean(word, spellings)} 'interestengine help <engine>' lists an engine's flags.");
        }

        var names = Engines.Words.Append(SettingsCommand.Word).Concat(Flags.All.Select(flag => flag.Name.TrimStart('-')));
        var closest = Suggestions.Closest(word, names);
        var meant = closest is null ? ""
            : Engines.Find(closest) is not null || closest == SettingsCommand.Word ? $" Did you mean '{closest}'?"
            : $" Did you mean '--{closest}'?";
        return new UsageException(
            $"There's no help on '{word}': it's no engine or flag.{meant} 'interestengine help' lists the engines.");
    }
}
