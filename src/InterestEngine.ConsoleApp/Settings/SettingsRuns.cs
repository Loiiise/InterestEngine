using System.Globalization;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// The runs a command makes from a settings file or the website's examples: the engines it picks (the first of its kind
/// for an engine command, every engine for <c>from-settings</c>, or those <c>--engine-settings</c> names), each under the
/// tax and inflation settings it names or under those <c>--tax-settings</c> and <c>--inflation-settings</c> pick. Every
/// combination runs, engine by engine, then tax setting by tax setting, then inflation setting by inflation setting.
/// What can't run is refused before anything runs; what runs the same, or a flag that doesn't count in some runs, is said.
/// </summary>
internal static class SettingsRuns
{
    private const string EngineFlag = "--engine-settings";
    private const string TaxFlag = "--tax-settings";
    private const string InflationFlag = "--inflation-settings";

    /// <summary>The runs of an engine command: one from the plain base, or those it picks from a file or the website's examples.</summary>
    public static RunSet OfEngine(RunCommand command, ConsoleEnvironment environment)
    {
        var engine = command.Engine;
        var example = command.Has("--example");
        var file = command.Values.FirstOrDefault(pair => pair.Key.Flag == "--settings").Value?.Text ?? command.ValueOf("--settings");
        Start(file, example, command.Has("--settings"));
        if (file is null && !example)
        {
            if (command.Has(EngineFlag))
            {
                throw new UsageException($"{EngineFlag} picks from a settings file: add --settings <file>.");
            }

            if (command.Has(TaxFlag))
            {
                throw new UsageException($"{TaxFlag} picks from a settings file: add --settings <file>, or name rules with --tax.");
            }

            if (command.Has(InflationFlag))
            {
                throw new UsageException($"{InflationFlag} picks from a settings file: add --settings <file>, or give a rate with --inflation.");
            }

            var start = SettingsBuilder.PlainOf(engine, environment.Time.GetLocalNow().Year);
            var plan = SettingsBuilder.Build(command, start, new RunOrigin());
            return new RunSet([plan]) { Name = plan.Output.Name };
        }

        var source = file is null ? null : SettingsSource.Read(file, environment);
        return new Picker(command.Flags, engine, source, source?.Here ?? SettingsFile.Examples()).Runs(command);
    }

    /// <summary>The runs of <c>from-settings</c>: every engine of the file or the website's examples, or those it picks.</summary>
    public static RunSet OfFile(SettingsCommand command, ConsoleEnvironment environment)
    {
        var example = command.Has("--example");
        Start(command.Settings?.Text, example, command.Settings?.Where == "--settings");
        var source = command.Settings is { } given ? SettingsSource.Read(given.Text, environment) : null;
        return new Picker(command.Flags, null, source, source?.Here ?? SettingsFile.Examples()).Runs(null);
    }

    /// <summary>Refuses a file together with the example, and an empty file name.</summary>
    private static void Start(string? file, bool example, bool byFlag)
    {
        if (file is not null && example)
        {
            throw new UsageException(byFlag
                ? "--settings and --example both say where the settings start: give one of them."
                : "A settings file and --example both say where the settings start: give one of them.");
        }

        if (file is { Length: 0 })
        {
            throw new UsageException("--settings needs a settings file, a share link, or - for standard input.");
        }
    }

    /// <summary>Picks the runs of one command from a settings file, or from the website's examples.</summary>
    /// <param name="flags">The command's flags.</param>
    /// <param name="engine">The engine of an engine command; <see langword="null"/> for <c>from-settings</c>.</param>
    /// <param name="source">The settings file; <see langword="null"/> for the website's examples.</param>
    /// <param name="here">The file as the website would hold it after importing it, or the website's examples.</param>
    private sealed class Picker(IReadOnlyDictionary<Flag, IReadOnlyList<string>> flags, EngineInfo? engine, SettingsSource? source, SettingsFile here)
    {
        private readonly List<string> _warnings = [];

        /// <summary>Whether a flag was given, by its name.</summary>
        private bool Has(string name) => flags.Keys.Any(flag => flag.Name == name);

        /// <summary>The value a flag was given, by its name.</summary>
        private string? ValueOf(string name) => flags.FirstOrDefault(pair => pair.Key.Name == name).Value is { Count: > 0 } values ? values[0] : null;

        /// <summary>The words of a list, by its name; <see langword="null"/> when it wasn't given.</summary>
        private IReadOnlyList<string>? ListOf(string name) => flags.FirstOrDefault(pair => pair.Key.Name == name).Value;

        /// <summary>How a sentence that starts with the settings names them.</summary>
        private string Subject => source?.Subject ?? "The website's examples";

        /// <summary>How the middle of a sentence names the settings.</summary>
        private string Shown => source?.Shown ?? "the website's examples";

        /// <summary>How a command names the settings: <c>-s my-settings.json</c>, or <c>--example</c>.</summary>
        private string Argument => source is null ? "--example" : $"-s {Words.Quoted(source.Given)}";

        /// <summary>The runs, with what they warn about, after every refusal.</summary>
        /// <param name="command">The engine command, with its values; <see langword="null"/> for <c>from-settings</c>.</param>
        public RunSet Runs(RunCommand? command)
        {
            if (engine is null)
            {
                RefuseEngineFlags();
            }

            var engines = PickEngines();
            var taxes = Pick(TaxFlag, "tax setting", SettingsPart.TaxSettings, ListOf(TaxFlag), Listed(SettingsPart.TaxSettings), name => here.FindTaxSetting(name)?.Name);
            var inflations = Pick(
                InflationFlag, "inflation setting", SettingsPart.InflationSettings, ListOf(InflationFlag), Listed(SettingsPart.InflationSettings),
                name => here.FindInflationSetting(name)?.Name);
            CheckReferences(engines, taxes is not null || Has("--tax"), inflations is not null || Has("--inflation"));

            var picked = here.Runs([.. engines.Select(item => item.Name)], taxes, inflations);
            var several = picked.Count > 1;
            var plans = new List<RunPlan>();
            var skipped = new Dictionary<string, List<(int Number, string Engine, string Message)>>(StringComparer.Ordinal);
            for (var index = 0; index < picked.Count; index++)
            {
                var run = picked[index];
                var info = Engines.Of(run.Settings.Engine);
                var origin = new RunOrigin
                {
                    Source = source,
                    From = here,
                    Example = source is null,
                    EngineName = run.Engine,
                    TaxSetting = run.Settings is ITaxedSettings ? here.FindTaxSetting(run.TaxSetting) : null,
                    TaxSettingName = run.TaxSetting,
                    InflationSettingName = run.InflationSetting,
                    Several = several,
                };

                // from-settings gives each run the flags its kind takes; a flag of other kinds doesn't count in it.
                var own = new Dictionary<Flag, IReadOnlyList<string>>();
                foreach (var (flag, words) in command?.Flags ?? flags)
                {
                    if (flag.IsFor(info.Kind))
                    {
                        own[flag] = words;
                    }
                    else
                    {
                        Skip(flag.Name, index + 1, run.Engine, $"{flag.Name} isn't a flag of {KindWords.The([info.Kind])}. Leave {flag.Name} out.");
                    }
                }

                var runCommand = command is null ? new RunCommand(info, new Dictionary<ValueSlot, GivenValue>(), own) : command with { Flags = own };
                var start = run.Settings;
                while (true)
                {
                    try
                    {
                        plans.Add(SettingsBuilder.Build(runCommand, start, origin) with { Number = index + 1 });
                        break;
                    }
                    catch (NotCountedException exception) when (several)
                    {
                        // It runs without the flag, from settings the flags haven't touched; the flag is refused only when
                        // it counts in no run.
                        Skip(exception.Flag, index + 1, run.Engine, exception.Message);
                        runCommand = runCommand with
                        {
                            Flags = runCommand.Flags.Where(pair => pair.Key.Name != exception.Flag).ToDictionary(),
                        };
                        start = here.Runs([run.Engine], taxes is null ? null : [run.TaxSetting!], inflations is null ? null : [run.InflationSetting!])[0].Settings;
                    }
                }
            }

            void Skip(string flag, int number, string name, string message)
            {
                if (!skipped.TryGetValue(flag, out var list))
                {
                    skipped[flag] = list = [];
                }

                list.Add((number, name, message));
            }

            foreach (var (flag, runs) in skipped)
            {
                if (runs.Count == plans.Count)
                {
                    throw new UsageException(runs[0].Message);
                }

                var numbers = runs.Select(skip => skip.Number.ToString(CultureInfo.InvariantCulture)).ToList();
                var which = runs.Count == 1 ? $"run {numbers[0]}" : $"runs {Names.And(numbers)}";
                _warnings.Add(
                    $"{flag} doesn't count in {which} ({string.Join(", ", runs.Select(skip => skip.Engine))}), which " +
                    $"{(runs.Count == 1 ? "runs" : "run")} without it.");
            }

            Same(plans, taxes, inflations);
            if (several)
            {
                // The runs' own warnings come with the command's, before the first run, each once.
                _warnings.AddRange(plans.SelectMany(plan => plan.Warnings).Distinct().Where(warning => !_warnings.Contains(warning)));
                plans = [.. plans.Select(plan => plan with { Warnings = [] })];
            }

            var name = ValueOf("--name") ?? engine?.Name ?? SettingsCommand.Word;
            if (several)
            {
                plans = NameFiles(plans, taxes is { Count: > 1 }, inflations is { Count: > 1 }, name);
            }

            return new RunSet(plans)
            {
                Name = several ? name : plans[0].Output.Name,
                Warnings = _warnings,
                Counted = Counted(engines.Count, taxes?.Count, inflations?.Count),
            };
        }

        /// <summary>Refuses an engine's own flag for from-settings, with a command that takes it.</summary>
        private void RefuseEngineFlags()
        {
            foreach (var (flag, words) in flags)
            {
                if (SettingsCommand.Takes(flag))
                {
                    continue;
                }

                var given = flag.IsSwitch ? flag.Name
                    : flag.Arity == FlagArity.List ? $"{flag.Name} {string.Join(' ', words.Select(Words.Quoted))}"
                    : $"{flag.Name} {Words.Quoted(words[0])}";
                var takes = here.Engines.All.FirstOrDefault(item => flag.IsFor(item.Engine));
                var like = takes is null
                    ? $"interestengine {Engines.Of(flag.Engines.First()).Name} {Argument} {given}"
                    : $"interestengine {Engines.Of(takes.Engine).Name} {Argument}" +
                      (source is null ? "" : $" {EngineFlag} {Words.Quoted(takes.Name)}") + $" {given}";
                throw new UsageException(
                    $"{flag.Name} is a flag of {KindWords.The(flag.Engines)}, and {SettingsCommand.Word} runs every kind. Run one " +
                    $"engine with it, like {like}.");
            }
        }

        /// <summary>The engines that run: those named, every one, or for an engine command the first of its kind.</summary>
        private List<IEngineSettings> PickEngines()
        {
            IReadOnlyList<IEngineSettings> pool = engine is null ? here.Engines.All : here.Engines.Of(engine.Kind);
            IEnumerable<SettingsPart> parts = engine is null ? Enum.GetValues<EngineKind>().Select(SettingsParts.Of) : [SettingsParts.Of(engine.Kind)];
            var problems = source?.Problems.Where(problem => parts.Contains(problem.Part)).ToList() ?? [];
            var words = ListOf(EngineFlag);
            if (pool.Count == 0)
            {
                if (problems.Count > 0)
                {
                    throw source!.Unreadable(problems[0]);
                }

                throw engine is not null && source is not null ? source.Missing(engine)
                    : new FilesException($"{Subject} {(source is null ? "hold" : "holds")} no engine to run: export one from the website.");
            }

            if (words is null && engine is not null)
            {
                // The first of its kind, unless that one can't be read.
                if (problems.FirstOrDefault(problem => problem.Index is null or 0) is { } first)
                {
                    throw source!.Unreadable(first);
                }

                if (pool.Count > 1)
                {
                    var others = pool.Count == 2 ? "runs both" : $"runs all {Words.Count(pool.Count)}";
                    _warnings.Add(
                        $"{Subject} has {KindWords.Count(engine.Kind, pool.Count)}; this runs the first, '{pool[0].Name}'. {EngineFlag} " +
                        $"picks another, and {EngineFlag} all {others}.");
                }

                return [pool[0]];
            }

            if (words is null || IsAll(EngineFlag, words))
            {
                if (problems.Count > 0)
                {
                    throw source!.Unreadable(problems[0]);
                }

                return [.. pool];
            }

            var chosen = new List<IEngineSettings>();
            foreach (var word in words)
            {
                var found = here.Engines.Find(word);
                if (found is not null && engine is not null && found.Engine != engine.Kind)
                {
                    throw new UsageException(
                        $"'{found.Name}' is a {KindWords.One(found.Engine)}, not a {KindWords.One(engine.Kind)}: run it with interestengine " +
                        $"{Engines.Of(found.Engine).Name}, or with {SettingsCommand.Word}.");
                }

                if (found is null)
                {
                    var problem = problems.FirstOrDefault(problem => SettingsNames.Same(problem.Name, word))
                        ?? problems.FirstOrDefault(problem => problem.Name is null);
                    if (problem is not null)
                    {
                        throw source!.Unreadable(problem);
                    }

                    var what = engine is null ? "engine" : KindWords.One(engine.Kind);
                    throw HasNo(what, word, [.. pool.Select(item => item.Name)]);
                }

                if (chosen.Any(item => SettingsNames.Same(item.Name, found.Name)))
                {
                    _warnings.Add($"{EngineFlag} names '{found.Name}' twice: it runs once.");
                    continue;
                }

                chosen.Add(found);
            }

            return chosen;
        }

        /// <summary>
        /// The names of the tax or inflation settings picked, as the file has them; <see langword="null"/> when the flag
        /// isn't given, so each engine takes its own.
        /// </summary>
        private List<string>? Pick(
            string flag, string what, SettingsPart part, IReadOnlyList<string>? words, IReadOnlyList<string> listed, Func<string, string?> find)
        {
            if (words is null)
            {
                return null;
            }

            var problems = source?.Problems.Where(problem => problem.Part == part).ToList() ?? [];
            if (IsAll(flag, words))
            {
                if (problems.Count > 0)
                {
                    throw source!.Unreadable(problems[0]);
                }

                return [.. listed];
            }

            var chosen = new List<string>();
            foreach (var word in words)
            {
                if (find(word) is not { } found)
                {
                    var problem = problems.FirstOrDefault(problem => SettingsNames.Same(problem.Name, word))
                        ?? problems.FirstOrDefault(problem => problem.Name is null);
                    throw problem is not null ? source!.Unreadable(problem) : HasNo(what, word, listed);
                }

                if (chosen.Exists(name => SettingsNames.Same(name, found)))
                {
                    _warnings.Add($"{flag} names '{found}' twice: it runs once.");
                    continue;
                }

                chosen.Add(found);
            }

            return chosen;
        }

        /// <summary>Whether a list is <c>all</c>; refused with names next to it.</summary>
        private static bool IsAll(string flag, IReadOnlyList<string> words)
        {
            if (!words.Any(word => SettingsNames.Same(word, SettingsNames.All)))
            {
                return false;
            }

            return words.Count == 1 ? true : throw new UsageException($"{flag} takes all or names, not both.");
        }

        /// <summary>
        /// The names a list of settings has for <c>all</c> and for a refusal: the file's, when it holds that list, and
        /// otherwise the website's, which its engines then take.
        /// </summary>
        private IReadOnlyList<string> Listed(SettingsPart part)
        {
            var file = source?.File;
            return part == SettingsPart.TaxSettings
                ? [.. (file is { TaxSettings.Count: > 0 } ? file.TaxSettings : here.TaxSettings).Select(setting => setting.Name)]
                : [.. (file is { InflationSettings.Count: > 0 } ? file.InflationSettings : here.InflationSettings).Select(setting => setting.Name)];
        }

        /// <summary>The refusal of a name the settings don't have, with the one it may have meant and every one they have.</summary>
        private UsageException HasNo(string what, string typed, IReadOnlyList<string> names)
        {
            var meant = Suggestions.DidYouMeanName(typed, names);
            var has = names.Count == 0 ? "none" : Names.And(names);
            return source is null
                ? new UsageException($"The website's examples have no {what} '{typed}'.{meant} They have {has}.")
                : new UsageException($"{source.Subject} has no {what} '{typed}'.{meant} It has {has}.");
        }

        /// <summary>
        /// Refuses an engine that runs with its own inflation or tax setting but names none, or one the settings don't
        /// have, unless a flag gives it; a taxed engine only, for the tax setting. A setting that can't be read is refused
        /// as such.
        /// </summary>
        private void CheckReferences(IReadOnlyList<IEngineSettings> engines, bool taxGiven, bool inflationGiven)
        {
            var lines = new List<string>();
            foreach (var item in engines)
            {
                var path = PathOf(item);
                if (!inflationGiven)
                {
                    Check(item, $"{path}.inflationSetting", item.InflationSetting, "inflation setting", SettingsPart.InflationSettings,
                        here.FindInflationSetting(item.InflationSetting) is not null, $"{InflationFlag} or --inflation", forTaxes: false);
                }

                if (!taxGiven && item is ITaxedSettings taxed && item.IsTaxed())
                {
                    Check(item, $"{path}.taxSetting", taxed.TaxSetting, "tax setting", SettingsPart.TaxSettings,
                        here.FindTaxSetting(taxed.TaxSetting) is not null, $"{TaxFlag} or --tax", forTaxes: true);
                }
            }

            if (lines.Count > 0)
            {
                throw new SettingsRefusedException(lines);
            }

            void Check(IEngineSettings item, string place, string? name, string what, SettingsPart part, bool found, string flagsText, bool forTaxes)
            {
                if (found)
                {
                    return;
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    lines.Add(
                        $"{place}: '{item.Name}' {(forTaxes ? "is taxed but names" : "names")} no {what}. Name one in the file, or pick one " +
                        $"with {flagsText}.");
                    return;
                }

                if (source?.ProblemOf(part, name) is { } problem)
                {
                    throw source.Unreadable(problem);
                }

                lines.Add(
                    $"{place}: '{item.Name}' names the {what} '{name}', which {Shown} {(source is null ? "don't" : "doesn't")} have. Name one " +
                    $"it has, or pick one with {flagsText}.");
            }
        }

        /// <summary>The place of an engine in the file, like <c>engines.mortgage[1]</c>.</summary>
        private string PathOf(IEngineSettings item)
        {
            try
            {
                return (source?.File ?? here).PathOf(SettingsItem.Engine(item));
            }
            catch (ArgumentException)
            {
                return here.PathOf(SettingsItem.Engine(item));
            }
        }

        /// <summary>Says when runs come out the same: every run's rules or inflation given by a flag, or an engine without taxes.</summary>
        private void Same(IReadOnlyList<RunPlan> plans, IReadOnlyList<string>? taxes, IReadOnlyList<string>? inflations)
        {
            if (taxes is { Count: > 1 })
            {
                if (ValueOf("--tax") is { } tax)
                {
                    _warnings.Add($"--tax {tax} gives every run the same rules, so the runs of the {Words.Count(taxes.Count)} tax settings come out the same.");
                }
                else
                {
                    foreach (var untaxed in plans.Where(plan => !plan.Settings.IsTaxed()).Select(plan => plan.EngineName).Distinct())
                    {
                        _warnings.Add(
                            $"{untaxed} isn't taxed, so its {Words.Count(taxes.Count)} runs with different tax settings come out the same.");
                    }
                }
            }

            if (inflations is { Count: > 1 } && ValueOf("--inflation") is { } inflation)
            {
                _warnings.Add(
                    $"--inflation {inflation} gives every run the same inflation, so the runs of the {Words.Count(inflations.Count)} " +
                    "inflation settings come out the same.");
            }
        }

        /// <summary>
        /// Names the runs' files: <c>[name-]engine[-tax setting][-inflation setting]</c>, each name written in the characters
        /// of a file name, the tax setting's when more than one is picked, the inflation setting's likewise. Runs whose names
        /// come out the same get a number. Refuses standard output, which writes one table, and a name too long for a file.
        /// </summary>
        private List<RunPlan> NameFiles(List<RunPlan> plans, bool taxNames, bool inflationNames, string commandName)
        {
            if (plans[0].Output.ToStandardOutput)
            {
                throw new UsageException(
                    $"-o - writes one table, and this command makes {Words.Count(plans.Count)} runs: pick one with {EngineFlag}, or write " +
                    "files with -o <folder>.");
            }

            var given = ValueOf("--name");
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var named = new List<RunPlan>();
            foreach (var plan in plans)
            {
                var parts = new List<string> { Slug(plan.EngineName, plan.Engine.Name) };
                if (taxNames && plan.TaxSettingName is { } tax)
                {
                    parts.Add(Slug(tax, "tax"));
                }

                if (inflationNames && plan.InflationSettingName is { } inflation)
                {
                    parts.Add(Slug(inflation, "inflation"));
                }

                var stem = (given is null ? "" : given + "-") + string.Join('-', parts);
                var name = stem;
                for (var number = 2; !taken.Add(name); number++)
                {
                    name = $"{stem}-{number.ToString(CultureInfo.InvariantCulture)}";
                }

                if (name.Length > RunNames.LongestName)
                {
                    throw new UsageException(
                        $"The files of {plan.Named} would be named {name}, of {Words.Count(name.Length)} characters, and a name has at " +
                        $"most {RunNames.LongestName}, so every file name of a run fits in the 255 characters a file name can have. " +
                        $"{(given is null ? "Shorter names in the file fit." : "A shorter --name fits, or shorter names in the file.")}");
                }

                named.Add(plan with { Output = plan.Output with { Name = name, FolderName = commandName } });
            }

            return named;
        }

        /// <summary>A name as a file name has it, or the word given when nothing of it is left.</summary>
        private static string Slug(string? name, string otherwise) => RunNames.Slug(name ?? "") is { Length: > 0 } slug ? slug : otherwise;

        /// <summary>How the runs add up: <c>5 engines × 2 tax settings × each engine's own inflation</c>.</summary>
        private static string Counted(int engines, int? taxes, int? inflations) =>
            $"{(engines == 1 ? "1 engine" : $"{Words.Count(engines)} engines")} × " +
            $"{taxes switch { null => "each engine's own tax setting", 1 => "1 tax setting", var count => $"{Words.Count(count.Value)} tax settings" }} × " +
            $"{inflations switch { null => "each engine's own inflation", 1 => "1 inflation setting", var count => $"{Words.Count(count.Value)} inflation settings" }}";
    }
}
