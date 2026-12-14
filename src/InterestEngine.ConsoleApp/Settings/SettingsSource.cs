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

/// <summary>
/// A website settings file that a command starts from (<c>--settings</c>, or the plan's value): read with
/// <see cref="SettingsFile.Read"/> and imported over the website's examples, the way the website's Export page imports it.
/// A file that can't be used, or that lacks the command's page, is refused with a <see cref="FilesException"/>.
/// </summary>
internal sealed class SettingsSource
{
    /// <summary>What a share link puts before the file it carries.</summary>
    private const string LinkMarker = "#settings=";

    /// <summary>What a page takes from the shared settings, by the names of its settings.</summary>
    private static readonly string[] Shared = ["StartYear", "Currency", "Inflation", "Scenarios", "TaxRules"];

    private SettingsSource(string given, SourceKind kind, SettingsFile here, bool hasShared, SettingsPart part)
    {
        Given = given;
        Kind = kind;
        Here = here;
        HasShared = hasShared;
        Part = part;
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

    /// <summary>
    /// What the website would hold after importing the file's shared settings and the command's page: every part, the
    /// website's examples where the file had nothing.
    /// </summary>
    public SettingsFile Here { get; }

    /// <summary>Whether the file held the shared settings; without them the page takes the website's.</summary>
    public bool HasShared { get; }

    /// <summary>The command's page.</summary>
    public SettingsPart Part { get; }

    /// <summary>The shared settings the page runs with: the file's, or the website's when it had none.</summary>
    public GeneralSettings General => Here.General!;

    /// <summary>Whether a value of the command is a share link rather than the name of a file.</summary>
    public static bool IsLink(string given) => given.Contains(LinkMarker, StringComparison.Ordinal);

    /// <summary>
    /// Reads a settings file, a share link or standard input (<c>-</c>), and imports its shared settings and the engine's
    /// page over the website's examples.
    /// </summary>
    /// <exception cref="FilesException">It can't be read, isn't a settings file, or doesn't hold the engine's page.</exception>
    public static SettingsSource Read(string given, EngineInfo engine, ConsoleEnvironment environment)
    {
        SourceKind kind;
        SettingsImport import;
        var marker = given.IndexOf(LinkMarker, StringComparison.Ordinal);
        if (given == "-")
        {
            kind = SourceKind.StandardInput;
            import = SettingsFile.Read(Limited(environment.In).TrimStart('﻿'));
        }
        else if (marker >= 0)
        {
            kind = SourceKind.Link;
            import = SettingsFile.ReadLinkData(given[(marker + LinkMarker.Length)..]);
        }
        else
        {
            kind = SourceKind.File;
            import = SettingsFile.Read(TextOf(given, environment.CurrentDirectory));
        }

        var part = PartOf(engine.Kind);
        if (import.Problem is { } problem)
        {
            throw new FilesException(ProblemText(problem, kind, given));
        }

        if (import.PartProblems.TryGetValue(part, out var pageProblem))
        {
            throw new FilesException(PartProblemText($"The {engine.Name} page in {Named(kind, given)}", pageProblem));
        }

        if (import.PartProblems.TryGetValue(SettingsPart.SettingsPage, out var sharedProblem))
        {
            throw new FilesException(PartProblemText($"The shared settings in {Named(kind, given)}", sharedProblem));
        }

        if (!import.File.Parts.Contains(part))
        {
            throw new FilesException(MissingText(engine, kind, given, import.Parts));
        }

        var here = import.File.ImportInto(SettingsFile.Examples(), [SettingsPart.SettingsPage, part]);
        return new SettingsSource(given, kind, here, import.File.General is not null, part);
    }

    /// <summary>The command's page, with the shared settings it runs with, as the website's page has it after the import.</summary>
    public IEngineSettings Page()
    {
        IEngineSettings page = Part switch
        {
            SettingsPart.CompoundInterest => Here.CompoundInterest!,
            SettingsPart.Mortgage => Here.Mortgage!,
            SettingsPart.Pension => Here.Pension!,
            SettingsPart.Loan => Here.Loan!,
            _ => Here.Plan!,
        };
        General.ApplyTo(page);
        return page;
    }

    /// <summary>
    /// The place of a setting in the file, by the names the file writes, like <c>pages.plan.accounts[1].interestRate</c>
    /// or <c>general.inflation</c>; <see langword="null"/> for a shared setting the file didn't hold, which came from the
    /// website.
    /// </summary>
    /// <param name="field">The setting as an issue names it, like <c>Accounts[1].InterestRate</c>.</param>
    public string? PlaceOf(string field)
    {
        var end = field.IndexOfAny(['.', '[']);
        var root = end < 0 ? field : field[..end];
        if (!Shared.Contains(root, StringComparer.Ordinal))
        {
            return $"pages.{KeyOf(Part)}.{Json(field)}";
        }

        if (!HasShared)
        {
            return null;
        }

        // The plan's number of random futures has a setting of its own on the Settings page.
        return Part == SettingsPart.Plan && field == "Scenarios.Runs" ? "general.planRuns" : $"general.{Json(field)}";
    }

    /// <summary>The page part of an engine.</summary>
    public static SettingsPart PartOf(EngineKind engine) => engine switch
    {
        EngineKind.CompoundInterest => SettingsPart.CompoundInterest,
        EngineKind.Mortgage => SettingsPart.Mortgage,
        EngineKind.Pension => SettingsPart.Pension,
        EngineKind.Loan => SettingsPart.Loan,
        _ => SettingsPart.Plan,
    };

    /// <summary>The name a settings file writes a page under.</summary>
    private static string KeyOf(SettingsPart part) => part switch
    {
        SettingsPart.CompoundInterest => "compoundInterest",
        SettingsPart.Mortgage => "mortgage",
        SettingsPart.Pension => "pension",
        SettingsPart.Loan => "loan",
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

            return File.ReadAllText(path, Encoding.UTF8);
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

    /// <summary>A file without the command's page: what it holds instead, and what to do.</summary>
    private static string MissingText(EngineInfo engine, SourceKind kind, string given, IReadOnlyList<SettingsPart> parts)
    {
        var pages = parts.Where(part => part != SettingsPart.SettingsPage).Select(EngineOf).ToList();
        var holds = new List<string>();
        if (parts.Contains(SettingsPart.SettingsPage))
        {
            holds.Add("the shared settings");
        }

        if (pages.Count > 0)
        {
            holds.Add($"the {Names.And(pages.Select(page => page.Name))} {(pages.Count == 1 ? "page" : "pages")}");
        }

        var held = holds.Count == 0 ? "it holds nothing to run" : $"it holds {Names.And(holds)}";
        var run = pages.Count == 0 ? ""
            : kind == SourceKind.File
                ? $", or run a page it holds, like {(pages[0].Kind == EngineKind.Plan ? $"interestengine plan {Words.Quoted(given)}" : $"interestengine {pages[0].Name} --settings {Words.Quoted(given)}")}"
                : ", or run a page it holds with its own engine";
        var subject = kind switch
        {
            SourceKind.Link => "The link",
            SourceKind.StandardInput => "Standard input",
            _ => $"'{given}'",
        };
        return $"{subject} has no {engine.Name} page: {held}. Export it with that page from the website{run}.";
    }

    /// <summary>The engine of a page part.</summary>
    private static EngineInfo EngineOf(SettingsPart part) => Engines.Of(part switch
    {
        SettingsPart.CompoundInterest => EngineKind.CompoundInterest,
        SettingsPart.Mortgage => EngineKind.Mortgage,
        SettingsPart.Pension => EngineKind.Pension,
        SettingsPart.Loan => EngineKind.Loan,
        _ => EngineKind.Plan,
    });
}
