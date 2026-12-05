using System.Text.Json;
using InterestEngine.Runner;

namespace InterestEngine.Web.Browser;

/// <summary>
/// The settings every page shares, which the Settings page edits, and the presets of one's own. Both are kept in this
/// browser, as versioned JSON; the countries' figures always come from the site itself, so they're never stored.
/// </summary>
/// <remarks>
/// When the site starts, rules that weren't changed are brought in line with their preset
/// (<see cref="TaxPresetCatalog.Refresh"/>), so the newest figures move on with the site. Every page applies these
/// settings to its own when it opens (<see cref="GeneralSettings.ApplyTo"/>).
/// </remarks>
public sealed class SharedSettings(BrowserStorage storage)
{
    private const string GeneralKey = "interestengine.settings.general";

    private const string PresetsKey = "interestengine.taxpresets";

    private GeneralSettings? _general;

    private TaxPresetCatalog? _catalog;

    private string _rememberedGeneral = "";

    private string _rememberedPresets = "";

    /// <summary>The shared settings.</summary>
    public GeneralSettings General
    {
        get
        {
            Load();
            return _general!;
        }
    }

    /// <summary>Every set of tax rules to pick from, with the presets of one's own.</summary>
    public TaxPresetCatalog Catalog
    {
        get
        {
            Load();
            return _catalog!;
        }
    }

    /// <summary>Remembers what changed, if anything did.</summary>
    public void Save()
    {
        var general = RunnerJson.Serialize(General);
        if (general != _rememberedGeneral)
        {
            storage.Set(GeneralKey, general);
            _rememberedGeneral = general;
        }

        var presets = RunnerJson.Serialize(Catalog.Own);
        if (presets != _rememberedPresets)
        {
            storage.Set(PresetsKey, presets);
            _rememberedPresets = presets;
        }
    }

    /// <summary>
    /// Replaces the shared settings and the presets of one's own, as an import or its undo does, and remembers them. They
    /// aren't brought in line with their presets again: an import already did that (<see cref="SettingsFile.ImportInto"/>),
    /// and an undo puts back exactly what was here.
    /// </summary>
    /// <param name="general">The shared settings, which this class keeps from now on.</param>
    /// <param name="presets">The presets of one's own, which the catalog keeps from now on.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public void Replace(GeneralSettings general, OwnTaxPresets presets)
    {
        ArgumentNullException.ThrowIfNull(general);
        ArgumentNullException.ThrowIfNull(presets);
        Load();
        _general = general;
        _catalog = new TaxPresetCatalog(presets);
        Save();
    }

    /// <summary>
    /// Puts the prices, the random futures, the start year and the currency back to their defaults. The tax rules stay as
    /// they are, changed or not, and so do the presets of one's own: the rules have a way back of their own, which asks
    /// before it replaces changes.
    /// </summary>
    public void Reset()
    {
        var current = General;
        _general = new GeneralSettings
        {
            TaxChoice = current.TaxChoice,
            TaxRules = current.TaxRules,
            TaxRulesChanged = current.TaxRulesChanged,
        };
        Save();
    }

    private void Load()
    {
        if (_general is not null)
        {
            return;
        }

        _catalog = new TaxPresetCatalog(Read<OwnTaxPresets>(PresetsKey) ?? new OwnTaxPresets());
        _general = Read<GeneralSettings>(GeneralKey) ?? new GeneralSettings();
        _catalog.Refresh(_general);
        Save();
    }

    /// <summary>Remembered settings, or <see langword="null"/> when there are none or they can't be read.</summary>
    private T? Read<T>(string key)
        where T : class, ISettings
    {
        if (storage.Get(key) is not { } json)
        {
            return null;
        }

        try
        {
            return RunnerJson.Deserialize<T>(json);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Written by a later version, or damaged: the defaults are a better start than nothing.
            return null;
        }
    }
}
