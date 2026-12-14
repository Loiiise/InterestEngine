using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// Every set of tax rules a page can pick: the countries' versions, which come from InterestEngine.Data and are never
/// stored, blank rules, and presets of one's own, which the browser keeps (<see cref="Own"/>). Each entry says who made it
/// (<see cref="PresetOrigin"/>).
/// </summary>
/// <remarks>
/// The countries' figures always come from the site itself, so a correction or a newer year reaches every visitor; only
/// what a visitor made is stored. Names of one's own presets are compared without regard to case or the spaces around
/// them.
/// </remarks>
public sealed class TaxPresetCatalog
{
    /// <summary>The longest name a preset of one's own can have.</summary>
    public const int MaximumNameLength = 60;

    /// <summary>Creates a catalog with the presets of one's own the browser keeps.</summary>
    /// <param name="own">The presets of one's own; the catalog changes them in place.</param>
    /// <exception cref="ArgumentNullException"><paramref name="own"/> is <see langword="null"/>.</exception>
    public TaxPresetCatalog(OwnTaxPresets own)
    {
        ArgumentNullException.ThrowIfNull(own);
        Own = own;
    }

    /// <summary>The presets of one's own, for the browser to keep after every change.</summary>
    public OwnTaxPresets Own { get; }

    /// <summary>
    /// Every preset, in the order a page lists them: each country with figures, its newest first and then each year from
    /// the newest back; then blank rules; then the presets of one's own, in the order they were saved.
    /// </summary>
    public IReadOnlyList<TaxPresetEntry> Entries
    {
        get
        {
            var entries = new List<TaxPresetEntry>();
            foreach (var country in TaxSystemPresets.Countries)
            {
                entries.Add(new TaxPresetEntry(TaxChoice.Newest(country), PresetOrigin.System));
                foreach (var year in TaxSystemPresets.Years(country).Reverse())
                {
                    entries.Add(new TaxPresetEntry(TaxChoice.Of(country, year), PresetOrigin.System));
                }
            }

            entries.Add(new TaxPresetEntry(TaxChoice.Blank(), PresetOrigin.System));
            entries.AddRange(Own.Presets.Select(preset => new TaxPresetEntry(TaxChoice.Own(preset.Name), PresetOrigin.User)));
            return entries;
        }
    }

    /// <summary>The rules of a preset, as values of their own.</summary>
    /// <param name="choice">The preset.</param>
    /// <returns>A copy for every call, so editing it changes nothing else.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The choice names no preset: a country without figures, a year before its first figures, or a name of one's own
    /// that isn't there.
    /// </exception>
    public TaxSystemData RulesOf(TaxChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        switch (choice.Kind)
        {
            case TaxChoiceKind.Country:
                var years = Enum.IsDefined(choice.Country) ? TaxSystemPresets.Years(choice.Country) : [];
                if (years.Count == 0)
                {
                    throw new ArgumentException($"There are no figures for {choice.Country}.", nameof(choice));
                }

                var year = choice.Year ?? years[^1];
                if (year < years[0])
                {
                    throw new ArgumentException(
                        $"There are no figures for {choice.Country} from before {years[0]}.",
                        nameof(choice));
                }

                return TaxSystemPresets.Version(choice.Country, year).Rules;

            case TaxChoiceKind.Own:
                return (Find(choice.Name)
                        ?? throw new ArgumentException($"No preset of one's own is called \"{choice.Name}\".", nameof(choice)))
                    .Rules.Copy();

            case TaxChoiceKind.Blank:
                return new TaxSystemData();

            default:
                throw new ArgumentException("The kind of choice is not a defined value.", nameof(choice));
        }
    }

    /// <summary>Picks a preset: its rules replace those of the settings, which are then unchanged again.</summary>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no preset.</exception>
    public void Pick(GeneralSettings settings, TaxChoice choice)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.TaxRules = RulesOf(choice);
        settings.TaxChoice = choice with { };
        settings.TaxRulesChanged = false;
    }

    /// <summary>
    /// Brings rules that weren't changed in line with their preset, as when the site gets newer figures or a correction.
    /// Changed rules stay as they are. When the preset is gone, such as one's own deleted in another window, the rules
    /// stay too, and count as changed.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public void Refresh(GeneralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.TaxRulesChanged)
        {
            return;
        }

        try
        {
            settings.TaxRules = RulesOf(settings.TaxChoice);
        }
        catch (ArgumentException)
        {
            settings.TaxRulesChanged = true;
        }
    }

    /// <summary>Undoes the changes: the rules of the preset replace those of the settings.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no preset.</exception>
    public void Revert(GeneralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.TaxRules = RulesOf(settings.TaxChoice);
        settings.TaxRulesChanged = false;
    }

    /// <summary>
    /// Checks a name for a preset of one's own: it's needed, at most <see cref="MaximumNameLength"/> characters, and no
    /// other preset of one's own may have it.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="except">The name of a preset being renamed, which the new name may equal.</param>
    /// <returns>The problems, with the path <c>Name</c>; none for a good name.</returns>
    public IReadOnlyList<SettingsIssue> CheckName(string? name, string? except = null)
    {
        var issues = new List<SettingsIssue>();
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            issues.Add(new SettingsIssue(NameField, IssueKind.Required));
            return issues;
        }

        Checks.AtMost(issues, NameField, trimmed.Length, MaximumNameLength);
        if (Find(trimmed) is not null && !SameName(trimmed, except))
        {
            issues.Add(new SettingsIssue(NameField, IssueKind.Duplicate));
        }

        return issues;
    }

    /// <summary>
    /// Saves the rules of the settings as a preset of one's own, made from the preset they came from, and picks it.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="name">The name, without the spaces around it.</param>
    /// <param name="today">The date it is saved on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The name breaks a rule of <see cref="CheckName"/>.</exception>
    public void SaveAs(GeneralSettings settings, string name, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Usable(name, except: null, nameof(name));

        var basedOn = settings.TaxChoice switch
        {
            { Kind: TaxChoiceKind.Country } country => country with { },
            { Kind: TaxChoiceKind.Own } own => Find(own.Name)?.BasedOn is { } earlier ? earlier with { } : null,
            _ => null,
        };
        var trimmed = name.Trim();
        Own.Presets.Add(new OwnTaxPreset { Name = trimmed, BasedOn = basedOn, Saved = today, Rules = settings.TaxRules.Copy() });
        settings.TaxChoice = TaxChoice.Own(trimmed);
        settings.TaxRulesChanged = false;
    }

    /// <summary>Saves the rules of the settings over the preset of one's own they came from.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// The rules don't come from a preset of one's own, which is there: a country's figures are never overwritten.
    /// </exception>
    public void Save(GeneralSettings settings, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.TaxChoice is not { Kind: TaxChoiceKind.Own } choice || Find(choice.Name) is not { } preset)
        {
            throw new InvalidOperationException(
                "The rules don't come from a preset of one's own, so there is nothing to save them over.");
        }

        preset.Rules = settings.TaxRules.Copy();
        preset.Saved = today;
        settings.TaxRulesChanged = false;
    }

    /// <summary>Renames a preset of one's own, also where the settings have picked it.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// No preset of one's own has <paramref name="name"/>, or <paramref name="newName"/> breaks a rule of
    /// <see cref="CheckName"/>.
    /// </exception>
    public void Rename(string name, string newName, GeneralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var preset = Find(name) ?? throw new ArgumentException($"No preset of one's own is called \"{name}\".", nameof(name));
        Usable(newName, except: preset.Name, nameof(newName));

        var trimmed = newName.Trim();
        if (settings.TaxChoice is { Kind: TaxChoiceKind.Own } choice && SameName(choice.Name, preset.Name))
        {
            settings.TaxChoice = TaxChoice.Own(trimmed);
        }

        preset.Name = trimmed;
    }

    /// <summary>
    /// Deletes a preset of one's own. Settings that had picked it keep its rules, as changed rules of the preset it was made
    /// from, or of blank rules, so nothing is lost before a page asks.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">No preset of one's own has <paramref name="name"/>.</exception>
    public void Delete(string name, GeneralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var preset = Find(name) ?? throw new ArgumentException($"No preset of one's own is called \"{name}\".", nameof(name));
        Own.Presets.Remove(preset);
        if (settings.TaxChoice is { Kind: TaxChoiceKind.Own } choice && SameName(choice.Name, preset.Name))
        {
            settings.TaxChoice = preset.BasedOn is { } basedOn ? basedOn with { } : TaxChoice.Blank();
            settings.TaxRulesChanged = true;
        }
    }

    /// <summary>The path of a name in the issues of <see cref="CheckName"/>.</summary>
    private const string NameField = "Name";

    /// <summary>The preset of one's own with a name, if there is one.</summary>
    private OwnTaxPreset? Find(string? name) => Own.Presets.Find(preset => SameName(preset.Name, name));

    /// <summary>Throws when a name breaks a rule of <see cref="CheckName"/>.</summary>
    private void Usable(string? name, string? except, string paramName)
    {
        if (CheckName(name, except) is [var issue, ..])
        {
            throw new ArgumentException($"The name can't be used: {issue.Kind}.", paramName);
        }
    }

    /// <summary>
    /// Whether two names are the same, without regard to case or the spaces around them; also how a settings file's presets
    /// meet those here (<see cref="SettingsFile.ImportInto(SettingsFile, IEnumerable{SettingsItem})"/>).
    /// </summary>
    internal static bool SameName(string? first, string? second) =>
        first is not null && second is not null && string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>One set of tax rules the catalog lists: where its rules come from, and who made it.</summary>
/// <param name="Choice">The preset.</param>
/// <param name="Origin">Whether the site made it or a visitor did.</param>
public sealed record TaxPresetEntry(TaxChoice Choice, PresetOrigin Origin);

/// <summary>Who made a preset.</summary>
public enum PresetOrigin
{
    /// <summary>The site: a country's figures, or blank rules. Never stored, never overwritten.</summary>
    System,

    /// <summary>A visitor, who saved it under a name of their own. Kept in the browser.</summary>
    User,
}

/// <summary>A preset of one's own: tax rules saved under a name.</summary>
public sealed class OwnTaxPreset
{
    /// <summary>The name, unique among the presets of one's own.</summary>
    public string Name { get; set; } = "";

    /// <summary>The preset it was made from, for the page to show; <see langword="null"/> when it began blank.</summary>
    public TaxChoice? BasedOn { get; set; }

    /// <summary>The date it was last saved on.</summary>
    public DateOnly Saved { get; set; }

    /// <summary>The rules.</summary>
    public TaxSystemData Rules { get; set; } = new();
}

/// <summary>The presets of one's own, as the browser keeps them.</summary>
public sealed class OwnTaxPresets : ISettings
{
    /// <inheritdoc />
    public int Version { get; set; } = RunnerJson.CurrentVersion;

    /// <summary>The presets, in the order they were saved.</summary>
    public List<OwnTaxPreset> Presets { get; set; } = [];
}
