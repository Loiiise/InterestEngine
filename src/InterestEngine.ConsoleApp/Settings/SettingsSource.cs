using System.Text;
using System.Text.Json;
using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>How a settings file reached the command: as a file, as a share link or on standard input.</summary>
internal enum SourceKind
{
    /// <summary>A file, read from the folder the command runs in.</summary>
    File,

    /// <summary>A share link, which carries the file after <c>#settings=</c>.</summary>
    Link,

    /// <summary>Standard input, given as <c>-</c>.</summary>
    StandardInput,
}

/// <summary>How the texts name the kinds of engine: a mortgage, 2 compound interest engines.</summary>
internal static class KindWords
{
    /// <summary>One engine of a kind: <c>mortgage</c>, <c>compound interest engine</c>.</summary>
    public static string One(EngineKind kind) => kind switch
    {
        EngineKind.CompoundInterest => "compound interest engine",
        EngineKind.Loan => "loan",
        EngineKind.Mortgage => "mortgage",
        EngineKind.Pension => "pension",
        _ => "plan",
    };

    /// <summary>A number of engines of a kind: <c>a mortgage</c>, <c>2 mortgages</c>.</summary>
    public static string Count(EngineKind kind, int count) => count == 1 ? $"a {One(kind)}" : $"{Words.Count(count)} {One(kind)}s";

    /// <summary>The kinds of some engines, for a sentence: <c>the loan and the mortgage</c>.</summary>
    public static string The(IEnumerable<EngineKind> kinds) => Names.And(kinds.Select(kind => $"the {One(kind)}"));
}

/// <summary>
/// A website settings file that a command runs from (<c>--settings</c>, or the value of the plan and from-settings): read
/// with <see cref="SettingsFile.Read"/> and imported over the website's own settings, the way the website's Export page
/// imports it: the file's engines, its shared settings or the website's, and its inflation and tax settings joined with
/// the website's by name. A file that can't be used is refused with a <see cref="FilesException"/>; an item that can't be
/// read is refused only when a run would use it.
/// </summary>
internal sealed class SettingsSource
{
    /// <summary>What a share link puts before the file it carries.</summary>
    private const string LinkMarker = "#settings=";

    /// <summary>What an engine took from the shared settings in a file of version 1, by the names of its settings.</summary>
    private static readonly string[] Shared = ["StartYear", "Currency", "Inflation", "Scenarios", "TaxRules"];

    private SettingsSource(string given, SourceKind kind, SettingsImport import, SettingsFile here, bool version1)
    {
        Given = given;
        Kind = kind;
        File = import.File;
        Problems = import.Problems;
        Here = here;
        IsVersion1 = version1;
    }

    /// <summary>The file as the command gave it: a path, a link, or <c>-</c>.</summary>
    public string Given { get; }

    /// <summary>How it reached the command.</summary>
    public SourceKind Kind { get; }

    /// <summary>How a text names it: the path as given, the link, or standard input.</summary>
    public string Shown => Kind switch
    {
        SourceKind.Link => "the link",
        SourceKind.StandardInput => "standard input",
        _ => Given,
    };

    /// <summary>How a sentence that starts with it names it: the path as given, The link, or Standard input.</summary>
    public string Subject => Kind switch
    {
        SourceKind.Link => "The link",
        SourceKind.StandardInput => "Standard input",
        _ => Given,
    };

    /// <summary>What the file holds, as read: the items that could be read.</summary>
    public SettingsFile File { get; }

    /// <summary>The items of the file that can't be read, each with why.</summary>
    public IReadOnlyList<ItemProblem> Problems { get; }

    /// <summary>
    /// What the website would hold after importing the whole file: its engines, its shared settings or the website's,
    /// and the website's inflation and tax settings with the file's joined in by name.
    /// </summary>
    public SettingsFile Here { get; }

    /// <summary>Whether the file held the shared settings; without them its engines take the website's.</summary>
    public bool HasShared => File.General is not null;

    /// <summary>Whether the file is of version 1, with a page per engine; its places are named the way it writes them.</summary>
    public bool IsVersion1 { get; }

    /// <summary>The shared settings the engines run with: the file's, or the website's when it had none.</summary>
    public GeneralSettings General => Here.General!;

    /// <summary>Whether a value of the command is a share link rather than the name of a file.</summary>
    public static bool IsLink(string given) => given.Contains(LinkMarker, StringComparison.Ordinal);

    /// <summary>
    /// What the website holds before an import: its shared settings, inflation settings and tax settings as a new visitor
    /// has them, and no engines, so only the file's engines run.
    /// </summary>
    public static SettingsFile Website()
    {
        var website = SettingsFile.Examples();
        website.Engines = new EngineLists();
        return website;
    }

    /// <summary>
    /// Reads a settings file, a share link or standard input (<c>-</c>), and imports it over the website's own settings.
    /// </summary>
    /// <exception cref="FilesException">It can't be read, isn't a settings file, or its shared settings can't be read.</exception>
    public static SettingsSource Read(string given, ConsoleEnvironment environment)
    {
        SourceKind kind;
        SettingsImport import;
        var version1 = false;
        var marker = given.IndexOf(LinkMarker, StringComparison.Ordinal);
        if (marker >= 0)
        {
            kind = SourceKind.Link;
            import = SettingsFile.ReadLinkData(given[(marker + LinkMarker.Length)..]);
        }
        else
        {
            kind = given == "-" ? SourceKind.StandardInput : SourceKind.File;
            var text = kind == SourceKind.StandardInput ? Limited(environment.In).TrimStart('\uFEFF') : TextOf(given, environment.CurrentDirectory);
            import = SettingsFile.Read(text);
            version1 = import.Problem is null && VersionOf(text) == 1;
        }

        if (import.Problem is { } problem)
        {
            throw new FilesException(ProblemText(problem, kind, given));
        }

        if (import.Problems.FirstOrDefault(item => item.Part == SettingsPart.General) is { } shared)
        {
            throw new FilesException(PartProblemText($"The shared settings in {Named(kind, given)}", shared.Problem));
        }

        var here = import.File.ImportInto(Website(), import.File.Items);
        return new SettingsSource(given, kind, import, here, version1);
    }

    /// <summary>
    /// The refusal of an item that a run would use but that can't be read: the shared settings, an inflation or tax
    /// setting, an engine, or a whole list.
    /// </summary>
    public FilesException Unreadable(ItemProblem problem) =>
        new(PartProblemText($"{Describe(problem)} in {Named(Kind, Given)}", problem.Problem));

    /// <summary>
    /// The problem of an item a run would use, by its part and name; <see langword="null"/> when it reads. A list that
    /// can't be read at all is the problem of every item of it.
    /// </summary>
    public ItemProblem? ProblemOf(SettingsPart part, string? name) =>
        Problems.FirstOrDefault(problem =>
            problem.Part == part && ((problem.Name is null && problem.Index is null) || (name is not null && SettingsNames.Same(problem.Name, name))));

    /// <summary>The refusal of a file without an engine of the command's kind: what it holds instead, and what to do.</summary>
    public FilesException Missing(EngineInfo engine)
    {
        var kinds = Enum.GetValues<EngineKind>()
            .Where(kind => File.Engines.Of(kind).Count > 0)
            .Select(kind => KindWords.Count(kind, File.Engines.Of(kind).Count))
            .ToList();
        var held = kinds.Count == 0 ? "it holds no engine to run" : $"it holds {Names.And(kinds)}";
        var run = kinds.Count == 0 ? ""
            : Kind == SourceKind.File ? $", or run what it holds with interestengine {SettingsCommand.Word} {Words.Quoted(Given)}"
            : $", or run what it holds with {SettingsCommand.Word}";
        var subject = Kind == SourceKind.File ? $"'{Given}'" : Subject;
        return new FilesException($"{subject} has no {KindWords.One(engine.Kind)}: {held}. Export one from the website{run}.");
    }

    /// <summary>
    /// The place of a setting of a run in the file, by the names the file writes, like
    /// <c>engines.plan[0].accounts[1].interestRate</c>, <c>inflationSettings[1].inflation</c> or <c>general.runs</c>;
    /// <see langword="null"/> for a setting that came from the website rather than the file.
    /// </summary>
    /// <param name="field">The setting as an issue names it, like <c>Accounts[1].InterestRate</c>.</param>
    /// <param name="engine">The engine of the run, as the file names it.</param>
    /// <param name="taxSetting">The tax setting the run took its rules from.</param>
    /// <param name="inflationSetting">The inflation setting the run took its prices from.</param>
    public string? PlaceOf(string field, IEngineSettings engine, string? taxSetting, string? inflationSetting)
    {
        var end = field.IndexOfAny(['.', '[']);
        var root = end < 0 ? field : field[..end];
        var isPlan = engine.Engine == EngineKind.Plan;
        if (IsVersion1)
        {
            if (!Shared.Contains(root, StringComparer.Ordinal))
            {
                return $"pages.{KeyOf(engine.Engine)}.{Json(field)}";
            }

            return !HasShared ? null : isPlan && field == "Scenarios.Runs" ? "general.planRuns" : $"general.{Json(field)}";
        }

        string? General(string key) => HasShared ? $"general.{key}" : null;
        string? Inflation(string key) => PathOf(SettingsItem.Inflation(inflationSetting ?? "")) is { } path ? $"{path}.{key}" : null;
        switch (field)
        {
            case "StartYear":
                return General("startYear");
            case "Scenarios.Runs":
                return General(isPlan ? "planRuns" : "runs");
            case "Scenarios.IncludeRandomRuns":
                return General("includeRandomRuns");
            case "Scenarios.Seed":
                return General("seed");
            case "Scenarios.Movement":
                return Inflation("movement");
            case "Scenarios.Correlation":
                return Inflation("correlation");
            case "Scenarios.Persistence":
                return Inflation("persistence");
            case "Scenarios":
                return General("runs");
        }

        if (root == "Inflation")
        {
            return Inflation(Json(field));
        }

        if (root == "TaxRules")
        {
            return PathOf(SettingsItem.Tax(taxSetting ?? "")) is { } path ? $"{path}.rules{Json(field)[root.Length..]}" : null;
        }

        return PathOf(SettingsItem.Engine(engine.Engine, engine.Name)) is { } enginePath ? $"{enginePath}.{Json(field)}" : null;
    }

    /// <summary>The place of an item in the file; <see langword="null"/> when the file doesn't hold it.</summary>
    private string? PathOf(SettingsItem item)
    {
        try
        {
            return File.PathOf(item);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The version a file says it is of, as far as its text can be read; 0 when it can't.</summary>
    private static int VersionOf(string text)
    {
        try
        {
            return System.Text.Json.Nodes.JsonNode.Parse(text)?["version"]?.GetValue<int>() ?? 0;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            return 0;
        }
    }

    /// <summary>How a sentence names an item that can't be read.</summary>
    private static string Describe(ItemProblem problem)
    {
        var (one, many) = problem.Part switch
        {
            SettingsPart.General => ("shared settings", "shared settings"),
            SettingsPart.InflationSettings => ("inflation setting", "inflation settings"),
            SettingsPart.TaxSettings => ("tax setting", "tax settings"),
            var part => (KindWords.One(SettingsParts.EngineOf(part)!.Value), KindWords.One(SettingsParts.EngineOf(part)!.Value) + "s"),
        };
        return problem switch
        {
            { Part: SettingsPart.General } => "The shared settings",
            { Name: { } name } => $"The {one} '{name}'",
            { Index: { } index } => $"The {Ordinal(index + 1)} {one}",
            _ => $"The {many}",
        };
    }

    /// <summary>A place in a list: 1st, 2nd, 3rd, 4th, 11th, 21st.</summary>
    private static string Ordinal(int number)
    {
        var suffix = (number % 100) is 11 or 12 or 13 ? "th" : (number % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return Words.Count(number) + suffix;
    }

    /// <summary>The name a file of version 1 writes an engine's page under.</summary>
    private static string KeyOf(EngineKind engine) => engine switch
    {
        EngineKind.CompoundInterest => "compoundInterest",
        EngineKind.Mortgage => "mortgage",
        EngineKind.Pension => "pension",
        EngineKind.Loan => "loan",
        _ => "plan",
    };

    /// <summary>A setting's path by the names JSON gives them: each name starts with a small letter, the indexes stay.</summary>
    private static string Json(string field) =>
        string.Join('.', field.Split('.').Select(segment =>
        {
            var index = segment.IndexOf('[', StringComparison.Ordinal);
            return index < 0
                ? JsonNamingPolicy.CamelCase.ConvertName(segment)
                : JsonNamingPolicy.CamelCase.ConvertName(segment[..index]) + segment[index..];
        }));

    /// <summary>Standard input, but never more than a settings file can hold and one character, so a larger one is too large.</summary>
    private static string Limited(TextReader reader)
    {
        var text = new StringBuilder();
        var buffer = new char[64 * 1024];
        int count;
        while ((count = reader.Read(buffer, 0, buffer.Length)) > 0)
        {
            text.Append(buffer, 0, count);
            if (text.Length > SettingsFile.MaximumLength + 1)
            {
                break;
            }
        }

        return text.ToString();
    }

    /// <summary>A file's text, read from the folder the command runs in; a byte order mark is left out.</summary>
    private static string TextOf(string given, string folder)
    {
        var path = Path.GetFullPath(given, folder);
        try
        {
            if (Directory.Exists(path))
            {
                throw new FilesException($"'{given}' is a folder, not a settings file: name the file in it.");
            }

            // A character takes at most four bytes, so a file of more bytes than that holds more than a settings file can.
            if (new FileInfo(path).Length > (4L * SettingsFile.MaximumLength) + 3)
            {
                throw new FilesException(ProblemText(ImportProblem.TooLarge, SourceKind.File, given));
            }

            return System.IO.File.ReadAllText(path, Encoding.UTF8);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new FilesException(
                $"The settings file '{given}' isn't there. Check its name and folder: it's read from where the command runs.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new FilesException($"The settings file '{given}' can't be read: {exception.Message}");
        }
    }

    /// <summary>How a sentence names the file in its middle.</summary>
    private static string Named(SourceKind kind, string given) => kind switch
    {
        SourceKind.Link => "the link",
        SourceKind.StandardInput => "standard input",
        _ => $"'{given}'",
    };

    /// <summary>What's wrong with the whole file, in the words of the website's Export page.</summary>
    private static string ProblemText(ImportProblem problem, SourceKind kind, string given)
    {
        var subject = kind switch
        {
            SourceKind.Link => "The link",
            SourceKind.StandardInput => "Standard input",
            _ => $"'{given}'",
        };
        return (problem, kind) switch
        {
            (ImportProblem.TooLarge, SourceKind.Link) =>
                "The link holds more than a settings link can. Copy all of the share link from the website and try again.",
            (ImportProblem.TooLarge, _) =>
                $"{subject} is too large to be a settings file: one is at most 5 MB.",
            (ImportProblem.LaterVersion, _) =>
                $"{subject} was made by a newer version of the website than this program reads: the newest interestengine " +
                "reads it.",
            (_, SourceKind.Link) =>
                "The link isn't a settings link: it may have been cut short. Copy all of the share link from the website and " +
                "try again.",
            _ =>
                $"{subject} isn't a settings file: the website's Export page writes one, and so does --save-settings.",
        };
    }

    /// <summary>What's wrong with one part of the file.</summary>
    private static string PartProblemText(string part, ImportProblem problem) => problem == ImportProblem.LaterVersion
        ? $"{part} was made by a newer version of the website than this program reads: the newest interestengine reads it."
        : $"{part} can't be read: a value is missing or of the wrong kind. Export it again from the website, or correct it by hand.";
}
