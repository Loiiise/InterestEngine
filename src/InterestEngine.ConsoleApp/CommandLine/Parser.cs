namespace InterestEngine.ConsoleApp;

/// <summary>What a command asks for: help, the version, or a run of an engine.</summary>
internal abstract record Command;

/// <summary>Help: the words after <c>help</c>, such as <c>mortgage --tax</c>; none for the overview.</summary>
internal sealed record HelpCommand(IReadOnlyList<string> Words) : Command;

/// <summary>The program's version.</summary>
internal sealed record VersionCommand : Command;

/// <summary>A value as it was typed, and where: by its flag, or by its position (an empty <see cref="Where"/>).</summary>
internal sealed record GivenValue(string Text, string Where);

/// <summary>A run of an engine: its values, as typed, and its flags with what each was given.</summary>
/// <param name="Engine">The engine.</param>
/// <param name="Values">The values given, by their slot; with <c>--example</c> some may be missing.</param>
/// <param name="Flags">
/// Every flag given, with its values: none for a switch, one each time for a flag that repeats, and every word of a list.
/// </param>
internal sealed record RunCommand(EngineInfo Engine, IReadOnlyDictionary<ValueSlot, GivenValue> Values, IReadOnlyDictionary<Flag, IReadOnlyList<string>> Flags) : Command
{
    /// <summary>Whether a flag was given.</summary>
    public bool Has(Flag flag) => Flags.ContainsKey(flag);

    /// <summary>Whether a flag was given, by its name.</summary>
    public bool Has(string name) => Flags.Keys.Any(flag => flag.Name == name);

    /// <summary>The value a flag was given, by its name; <see langword="null"/> when it wasn't.</summary>
    public string? ValueOf(string name) => Flags.FirstOrDefault(pair => pair.Key.Name == name).Value is { Count: > 0 } values ? values[0] : null;

    /// <summary>Every value a flag that repeats or a list was given, by its name, in order.</summary>
    public IReadOnlyList<string> ValuesOf(string name) => Flags.FirstOrDefault(pair => pair.Key.Name == name).Value ?? [];
}

/// <summary>
/// A run of what a settings file holds (<c>from-settings</c>): every engine, or those <c>--engine-settings</c> names, each
/// with the tax and inflation settings it names or those the settings flags pick.
/// </summary>
/// <param name="Settings">The settings file, link or <c>-</c> as given, by its position or by <c>--settings</c>; <see langword="null"/> with <c>--example</c>.</param>
/// <param name="Flags">Every flag given, with its values, as for <see cref="RunCommand"/>.</param>
internal sealed record SettingsCommand(GivenValue? Settings, IReadOnlyDictionary<Flag, IReadOnlyList<string>> Flags) : Command
{
    /// <summary>The word that starts the command.</summary>
    public const string Word = "from-settings";

    /// <summary>Whether a flag was given, by its name.</summary>
    public bool Has(string name) => Flags.Keys.Any(flag => flag.Name == name);

    /// <summary>The value a flag was given, by its name; <see langword="null"/> when it wasn't.</summary>
    public string? ValueOf(string name) => Flags.FirstOrDefault(pair => pair.Key.Name == name).Value is { Count: > 0 } values ? values[0] : null;

    /// <summary>Every value a flag that repeats or a list was given, by its name, in order.</summary>
    public IReadOnlyList<string> ValuesOf(string name) => Flags.FirstOrDefault(pair => pair.Key.Name == name).Value ?? [];
}

/// <summary>
/// Turns the words of a command into a <see cref="Command"/>: the engine first, then values and flags in any order. A
/// flag takes its value after a space or an '=', and a list every word after it up to the next flag; a word that starts
/// with a dash and a digit, such as <c>-500</c>, is a value, and so is a lone <c>-</c>; after <c>--</c> every word is a
/// value. Values by position fill the engine's values that no flag gave, in their order.
/// </summary>
internal static class Parser
{
    /// <summary>Reads a command.</summary>
    /// <exception cref="UsageException">The command can't be used as typed.</exception>
    public static Command Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0)
        {
            return new HelpCommand([]);
        }

        var first = args[0];
        if (first is "help" or "--help" or "-h")
        {
            return new HelpCommand([.. args.Skip(1)]);
        }

        if (first == "--version")
        {
            return new VersionCommand();
        }

        if (first == SettingsCommand.Word)
        {
            throw new NotImplementedException();
        }

        var engine = Engines.Find(first) ?? throw UnknownEngine(first);

        // Help after an engine shows its help, whatever else the command says, so a mistake elsewhere doesn't hide it.
        foreach (var word in args.Skip(1).TakeWhile(word => word != "--"))
        {
            if (word is "--help" or "-h")
            {
                return new HelpCommand([engine.Name]);
            }

            if (word == "--version")
            {
                return new VersionCommand();
            }
        }

        var flags = new Dictionary<Flag, IReadOnlyList<string>>();
        var positional = new List<string>();
        var endOfFlags = false;
        for (var index = 1; index < args.Count; index++)
        {
            var word = args[index];
            if (endOfFlags || !LooksLikeFlag(word))
            {
                positional.Add(word);
                continue;
            }

            if (word == "--")
            {
                endOfFlags = true;
                continue;
            }

            var equals = word.StartsWith("--", StringComparison.Ordinal) ? word.IndexOf('=', StringComparison.Ordinal) : -1;
            var name = equals < 0 ? word : word[..equals];
            var flag = Flags.Find(name) ?? throw UnknownFlag(name, engine);
            if (!flag.IsFor(engine.Kind))
            {
                throw NotAFlagOf(flag, engine);
            }

            if (flag.Arity == FlagArity.List)
            {
                // A list has no end mark of its own: it takes every word up to the next flag, a '--' or the end.
                List<string> words = equals >= 0 ? [word[(equals + 1)..]] : [];
                while (index + 1 < args.Count && !LooksLikeFlag(args[index + 1]))
                {
                    words.Add(args[++index]);
                }

                if (words.Count == 0)
                {
                    throw NeedsAValue(flag, engine);
                }

                if (!flags.TryAdd(flag, words))
                {
                    throw GivenTwice(flag);
                }

                continue;
            }

            string? value = null;
            if (flag.IsSwitch)
            {
                if (equals >= 0)
                {
                    throw new UsageException($"{flag.Name} takes no value: write {flag.Name} alone.");
                }
            }
            else if (equals >= 0)
            {
                value = word[(equals + 1)..];
            }
            else if (index + 1 < args.Count && !LooksLikeFlag(args[index + 1]))
            {
                value = args[++index];
            }
            else
            {
                throw NeedsAValue(flag, engine);
            }

            if (flags.TryGetValue(flag, out var earlier))
            {
                if (flag.Arity != FlagArity.Repeating)
                {
                    throw GivenTwice(flag);
                }

                flags[flag] = [.. earlier, value!];
            }
            else
            {
                flags[flag] = value is null ? [] : [value];
            }
        }

        return new RunCommand(engine, Assign(engine, positional, flags), flags);
    }

    /// <summary>Whether a word is a flag rather than a value: a dash and a letter, or <c>--</c>.</summary>
    public static bool LooksLikeFlag(string word) =>
        word.Length > 1 && word[0] == '-' && !char.IsAsciiDigit(word[1]) && word[1] != '.';

    /// <summary>The values by position in the slots no flag gave, after counting them: none too many, none missing.</summary>
    private static Dictionary<ValueSlot, GivenValue> Assign(EngineInfo engine, List<string> positional, Dictionary<Flag, IReadOnlyList<string>> flags)
    {
        var values = new Dictionary<ValueSlot, GivenValue>();
        var free = new List<ValueSlot>();
        var named = new List<ValueSlot>();
        foreach (var slot in engine.Values)
        {
            if (flags.FirstOrDefault(pair => pair.Key.Name == slot.Flag).Value is [var text])
            {
                values[slot] = new GivenValue(text, slot.Flag);
                named.Add(slot);
            }
            else
            {
                free.Add(slot);
            }
        }

        if (positional.Count > free.Count)
        {
            var extra = positional.Skip(free.Count).ToList();
            var quoted = Names.And(extra.Select(value => $"'{value}'"));
            var tooMany = extra.Count == 1 ? $"{quoted} is a value too many" : $"{quoted} are values too many";
            if (named.Count == 0)
            {
                throw new UsageException($"{tooMany}: {engine.Usage}.");
            }

            var flagNames = Names.And(named.Select(slot => slot.Flag));
            var left = free.Count == 0
                ? "so no value is left to give by position"
                : $"so the values by position are {Names.And(free.Select(slot => slot.Placeholder))}";
            throw new UsageException(
                $"{tooMany}: {flagNames} already {(named.Count == 1 ? "gives" : "give")} " +
                $"{Names.And(named.Select(slot => slot.Placeholder))}, {left}. Give each value once, by its position or by its flag.");
        }

        for (var index = 0; index < positional.Count; index++)
        {
            values[free[index]] = new GivenValue(positional[index], "");
        }

        // The example and a settings file give every value, so the values are optional then.
        var example = flags.Keys.Any(flag => flag.Name is "--example" or "--settings");
        var missing = engine.Values.Where(slot => !values.ContainsKey(slot)).ToList();
        if (missing.Count > 0 && !example)
        {
            throw new UsageException(
                $"{engine.Name} needs {Names.And(missing.Select(slot => slot.Placeholder))}: {engine.Usage}. " +
                $"Or start from the website's example with --example.{ListsEnd(flags.Keys)}");
        }

        return values;
    }

    /// <summary>
    /// Where the lists of a command end, for a message about missing values, as a list may have taken them; empty
    /// without a list.
    /// </summary>
    private static string ListsEnd(IEnumerable<Flag> flags)
    {
        var lists = flags.Where(flag => flag.Arity == FlagArity.List).Select(flag => flag.Name).ToList();
        return lists.Count switch
        {
            0 => "",
            1 => $" {lists[0]} takes every word up to the next flag: give the values before it, or end it with --.",
            _ => $" {Names.And(lists)} take every word up to the next flag: give the values before them, or end them with --.",
        };
    }

    private static UsageException NeedsAValue(Flag flag, EngineInfo engine)
    {
        var how = flag.UseFor(engine.Kind)!.Value;
        return new UsageException(how.Length == 0 ? $"{flag.Name} needs a value." : $"{flag.Name} needs a value: {how}.");
    }

    private static UsageException GivenTwice(Flag flag) => new($"{flag.Name} is given twice: give it once.");

    private static UsageException UnknownEngine(string word) =>
        word.StartsWith('-')
            ? new UsageException(
                $"A command starts with the engine, like 'interestengine loan 15000 7.9% 5', not with '{word}'. " +
                "'interestengine help' lists the engines.")
            : new UsageException(
                $"Unknown engine '{word}'.{Suggestions.DidYouMean(word, Engines.Words)} 'interestengine help' lists the engines.");

    private static UsageException UnknownFlag(string name, EngineInfo engine)
    {
        var own = Flags.All.Where(flag => flag.IsFor(engine.Kind)).SelectMany(Spellings);
        var suggestion = Suggestions.Closest(name, own) ?? Suggestions.Closest(name, Flags.All.SelectMany(Spellings));
        var meant = suggestion is null ? "" : $" Did you mean '{suggestion}'?";
        return new UsageException($"Unknown flag '{name}'.{meant} 'interestengine help {engine.Name}' lists its flags.");
    }

    private static UsageException NotAFlagOf(Flag flag, EngineInfo engine) =>
        new($"{flag.Name} isn't a flag of {engine.Name}: {Names.And(flag.Engines.Select(kind => Engines.Of(kind).Name))} " +
            $"{(flag.Engines.Count() == 1 ? "takes" : "take")} it. 'interestengine help {engine.Name}' lists its flags.");

    private static IEnumerable<string> Spellings(Flag flag) => flag.Short is { } shortName ? [flag.Name, shortName] : [flag.Name];
}
