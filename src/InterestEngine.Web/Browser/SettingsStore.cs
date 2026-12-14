using System.Text;
using System.Text.Json;
using InterestEngine.Runner;
using InterestEngine.Web.Localization;
using InterestEngine.Web.Pages.Taxes;
using Microsoft.Extensions.Localization;

namespace InterestEngine.Web.Browser;

/// <summary>
/// Everything the site remembers of the visitor's settings, in this browser: the shared settings, the lists of inflation
/// and tax settings, and the engines of every kind, as one settings file (<see cref="Here"/>) that the pages edit. Results
/// are never remembered: a returning visitor finds their numbers filled in and the page waiting for Calculate.
/// </summary>
/// <remarks>
/// <para>
/// Each list has a key of its own: <c>interestengine.settings.general</c>, <c>.taxes</c>, <c>.inflation</c> and one per
/// page, such as <c>.mortgage</c>, which holds that page's engines. A list is kept as a settings file holding only that
/// list, so the Runner reads it item by item and a damaged item is left out instead of the whole list. The engine a page
/// shows is remembered under <c>interestengine.shown.&lt;page&gt;</c>.
/// </para>
/// <para>
/// What version 1 of the site remembered, the shared settings with one set of tax rules, the presets of one's own, and one
/// settings per page, is converted once, through the Runner's reading of a version 1 file
/// (<see cref="SettingsFile.Read"/>), exactly as an imported file of version 1 would be.
/// </para>
/// <para>
/// When the site starts, tax rules that weren't changed are brought in line with their figures
/// (<see cref="TaxFigures.Refresh"/>), so the newest figures move on with the site, and every engine takes its settings
/// (<see cref="SettingsFile.Apply"/>).
/// </para>
/// </remarks>
public sealed class SettingsStore(BrowserStorage storage, IStringLocalizer<UiText> L)
{
    private const string Prefix = "interestengine.settings.";

    private const string GeneralKey = Prefix + "general";

    private const string TaxesKey = Prefix + "taxes";

    private const string InflationKey = Prefix + "inflation";

    private const string ShownPrefix = "interestengine.shown.";

    /// <summary>Where version 1 kept the presets of one's own, which are tax settings now.</summary>
    private const string Version1PresetsKey = "interestengine.taxpresets";

    /// <summary>What each key last held, so only what changed is written again.</summary>
    private readonly Dictionary<string, string> _remembered = [];

    private SettingsFile? _here;

    private SettingsNames? _names;

    /// <summary>
    /// What this browser holds: the shared settings, every inflation and tax setting, and every engine, at least one of
    /// each kind. The pages edit it in place and call <see cref="Save"/>.
    /// </summary>
    public SettingsFile Here
    {
        get
        {
            Load();
            return _here!;
        }
    }

    /// <summary>The shared settings, which the Settings page edits.</summary>
    public GeneralSettings General => Here.General!;

    /// <summary>The inflation setting the Settings page shows, while the site is open; <see langword="null"/> for the first.</summary>
    public string? ShownInflation { get; set; }

    /// <summary>The tax setting the Settings page shows, while the site is open; <see langword="null"/> for the first.</summary>
    public string? ShownTax { get; set; }

    /// <summary>The names the site gives what it makes, in the visitor's language.</summary>
    public SettingsNames Names => _names ??= SiteNames.Of(L);

    /// <summary>
    /// The key a page has, which is also its address, such as <c>mortgage</c>: in one place, so the pages and the Export
    /// page agree.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The part holds no engines.</exception>
    public static string KeyOf(SettingsPart part) => part switch
    {
        SettingsPart.CompoundInterest => "compound-interest",
        SettingsPart.Mortgage => "mortgage",
        SettingsPart.Pension => "pension",
        SettingsPart.Loan => "loan",
        SettingsPart.Plan => "plan",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "Only the engines have a page of their own."),
    };

    /// <summary>The key of the page of a kind of engine, such as <c>mortgage</c>.</summary>
    public static string KeyOf(EngineKind kind) => KeyOf(SettingsParts.Of(kind));

    /// <summary>
    /// The engine a page shows: the one it showed last, or the first of its kind when that one is gone.
    /// </summary>
    /// <param name="kind">The page's kind of engine.</param>
    public IEngineSettings Shown(EngineKind kind)
    {
        var engines = Here.Engines.Of(kind);
        var name = storage.Get(ShownPrefix + KeyOf(kind));
        return engines.FirstOrDefault(engine => SettingsNames.Same(engine.Name, name)) ?? engines[0];
    }

    /// <summary>Remembers the engine a page shows, so it opens on it next time.</summary>
    public void Show(IEngineSettings engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        storage.Set(ShownPrefix + KeyOf(engine.Engine), engine.Name);
    }

    /// <summary>Remembers every list that changed since it was last remembered.</summary>
    public void Save()
    {
        var here = Here;
        Write(GeneralKey, RunnerJson.Serialize(here.General!));
        Write(InflationKey, new SettingsFile { InflationSettings = here.InflationSettings }.ToJson());
        Write(TaxesKey, new SettingsFile { TaxSettings = here.TaxSettings }.ToJson());
        foreach (var kind in Enum.GetValues<EngineKind>())
        {
            var engines = new SettingsFile();
            foreach (var engine in here.Engines.Of(kind))
            {
                engines.Engines.Append(engine);
            }

            Write(Prefix + KeyOf(kind), engines.ToJson());
        }
    }

    /// <summary>
    /// Replaces everything this browser holds, as an import or its undo does, and remembers it. Each page then shows the
    /// engine it showed, when it's still there, or the first of its kind.
    /// </summary>
    /// <param name="file">What this browser holds from now on: shared settings, both lists and at least an engine of each kind.</param>
    public void Replace(SettingsFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        Load();
        file.Names = Names;
        _here = file;
        Complete(file);
        Save();
    }

    /// <summary>
    /// A copy of everything this browser holds, sharing nothing with it: for an export, a comparison, or to put back after
    /// an import.
    /// </summary>
    public SettingsFile Copy()
    {
        var copy = Here.Only(Here.Items);
        copy.Names = Names;
        return copy;
    }

    /// <summary>Gives every engine the settings it names, after the shared settings or a list changed.</summary>
    public void ApplyAll()
    {
        foreach (var engine in Here.Engines.All)
        {
            Here.Apply(engine);
        }
    }

    /// <summary>Puts the shared settings back to their defaults, keeping the history the rates are suggested from.</summary>
    public void ResetGeneral()
    {
        var history = General.History;
        Here.General = new GeneralSettings { History = history };
        ApplyAll();
        Save();
    }

    private void Load()
    {
        if (_here is not null)
        {
            return;
        }

        var here = IsVersion1() ? FromVersion1() : FromVersion2();
        here.Names = Names;
        _here = here;
        foreach (var tax in here.TaxSettings)
        {
            TaxFigures.Refresh(tax);
        }

        Complete(here);
        Save();
        storage.Remove(Version1PresetsKey);
    }

    /// <summary>
    /// Makes what's held whole: shared settings, an inflation and a tax setting, an engine of every kind, and every engine
    /// naming settings the lists have, then gives every engine its settings.
    /// </summary>
    private static void Complete(SettingsFile here)
    {
        var examples = SettingsFile.Examples(here.Names);
        here.General ??= new GeneralSettings();
        if (here.InflationSettings.Count == 0)
        {
            here.InflationSettings.Add(examples.InflationSettings[0]);
        }

        if (here.TaxSettings.Count == 0)
        {
            here.TaxSettings.Add(examples.TaxSettings[0]);
        }

        foreach (var kind in Enum.GetValues<EngineKind>())
        {
            if (here.Engines.Of(kind).Count == 0)
            {
                here.AddEngine(kind);
            }
        }

        // A list that couldn't be read whole leaves engines naming settings that are gone: they take the first.
        foreach (var engine in here.Engines.All)
        {
            if (here.FindInflationSetting(engine.InflationSetting) is null)
            {
                engine.InflationSetting = here.InflationSettings[0].Name;
            }

            if (engine is ITaxedSettings taxed && here.FindTaxSetting(taxed.TaxSetting) is null)
            {
                taxed.TaxSetting = here.TaxSettings[0].Name;
            }

            here.Apply(engine);
        }
    }

    /// <summary>
    /// Whether this browser holds what version 1 of the site remembered: presets of one's own, shared settings of version
    /// 1, or a page's settings on their own instead of a list.
    /// </summary>
    private bool IsVersion1()
    {
        if (storage.Get(Version1PresetsKey) is not null)
        {
            return true;
        }

        if (storage.Get(GeneralKey) is { } general && Number(general, "version") == 1)
        {
            return true;
        }

        return Enum.GetValues<EngineKind>().Any(kind => storage.Get(Prefix + KeyOf(kind)) is { } page && !Has(page, "format"));
    }

    /// <summary>What version 2 remembered: each list read on its own, item by item.</summary>
    private SettingsFile FromVersion2()
    {
        var here = new SettingsFile { Names = Names, General = ReadGeneral() };
        here.InflationSettings.AddRange(ReadList(InflationKey)?.InflationSettings ?? []);
        here.TaxSettings.AddRange(ReadList(TaxesKey)?.TaxSettings ?? []);
        foreach (var kind in Enum.GetValues<EngineKind>())
        {
            foreach (var engine in ReadList(Prefix + KeyOf(kind))?.Engines.Of(kind) ?? [])
            {
                here.Engines.Append(engine);
            }
        }

        return here;
    }

    /// <summary>
    /// What version 1 remembered, as a version 1 file read by the Runner and imported over the website's defaults: the shared
    /// settings become an inflation setting and a tax setting, every preset of one's own a tax setting, and every page an
    /// engine. What can't be read is left out, so the defaults stand in for it.
    /// </summary>
    private SettingsFile FromVersion1()
    {
        var json = new StringBuilder("{\"format\":\"interestengine.settings\",\"version\":1");
        if (storage.Get(GeneralKey) is { } general && IsObject(general))
        {
            json.Append(",\"general\":").Append(general);
            if (storage.Get(Version1PresetsKey) is { } presets && IsObject(presets))
            {
                json.Append(",\"taxPresets\":").Append(presets);
            }
        }

        var pages = new List<string>();
        foreach (var (kind, key) in Version1Pages)
        {
            if (storage.Get(Prefix + KeyOf(kind)) is { } page && IsObject(page) && !Has(page, "format"))
            {
                pages.Add($"\"{key}\":{page}");
            }
        }

        json.Append(",\"pages\":{").Append(string.Join(',', pages)).Append("}}");
        var website = SettingsFile.Examples(Names);
        var import = SettingsFile.Read(json.ToString(), Names);
        return import.Problem is null ? import.File.ImportInto(website, import.File.Items) : website;
    }

    /// <summary>The pages of version 1, by the names a version 1 file gives them.</summary>
    private static readonly (EngineKind Kind, string Key)[] Version1Pages =
    [
        (EngineKind.CompoundInterest, "compoundInterest"),
        (EngineKind.Mortgage, "mortgage"),
        (EngineKind.Pension, "pension"),
        (EngineKind.Loan, "loan"),
        (EngineKind.Plan, "plan"),
    ];

    /// <summary>The shared settings remembered, or the defaults when there are none or they can't be read.</summary>
    private GeneralSettings ReadGeneral()
    {
        if (storage.Get(GeneralKey) is not { } json)
        {
            return new GeneralSettings();
        }

        try
        {
            var general = RunnerJson.Deserialize<GeneralSettings>(json);
            _remembered[GeneralKey] = json;
            return general;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Written by a later version, or damaged: the defaults are a better start than nothing.
            return new GeneralSettings();
        }
    }

    /// <summary>A list remembered, as the file it was kept as, or <see langword="null"/> when there is none or it can't be read.</summary>
    private SettingsFile? ReadList(string key)
    {
        if (storage.Get(key) is not { } json)
        {
            return null;
        }

        var import = SettingsFile.Read(json, Names);
        return import.Problem is null ? import.File : null;
    }

    private void Write(string key, string json)
    {
        if (_remembered.TryGetValue(key, out var remembered) && remembered == json)
        {
            return;
        }

        storage.Set(key, json);
        _remembered[key] = json;
    }

    /// <summary>A whole number a JSON object holds under a name; <see langword="null"/> when it holds none or isn't JSON.</summary>
    private static int? Number(string json, string name)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(name, out var value)
                && value.TryGetInt32(out var number)
                ? number
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Whether JSON is an object that holds a name.</summary>
    private static bool Has(string json, string name)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty(name, out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Whether text is a JSON object, so it can stand in a file as it is.</summary>
    private static bool IsObject(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
