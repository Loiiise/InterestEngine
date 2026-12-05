using System.Text.Json;
using InterestEngine.Runner;

namespace InterestEngine.Web.Browser;

/// <summary>
/// Every page remembers its inputs in this browser, as the versioned JSON of its settings. Results are never remembered:
/// a returning visitor finds their numbers filled in and the page waiting for Calculate.
/// </summary>
public sealed class SettingsStore(BrowserStorage storage)
{
    /// <summary>
    /// The key a page remembers its settings under, which is also its address, such as <c>mortgage</c>: in one place, so
    /// the pages and the Export page agree.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The part is the Settings page, which <see cref="SharedSettings"/> keeps.</exception>
    public static string KeyOf(SettingsPart part) => part switch
    {
        SettingsPart.CompoundInterest => "compound-interest",
        SettingsPart.Mortgage => "mortgage",
        SettingsPart.Pension => "pension",
        SettingsPart.Loan => "loan",
        SettingsPart.Plan => "plan",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "The Settings page keeps its own settings."),
    };

    /// <summary>The page's remembered settings, or its example when there are none or they can't be read.</summary>
    /// <param name="page">The page's key, such as <c>mortgage</c>.</param>
    /// <param name="example">The page's example.</param>
    public TSettings Load<TSettings>(string page, Func<TSettings> example)
        where TSettings : class, IEngineSettings
    {
        if (storage.Get(Key(page)) is not { } json)
        {
            return example();
        }

        try
        {
            return RunnerJson.Deserialize<TSettings>(json);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Written by a later version, or damaged: the example is a better start than nothing.
            return example();
        }
    }

    /// <summary>Remembers the page's settings.</summary>
    public void Save<TSettings>(string page, TSettings settings)
        where TSettings : class, IEngineSettings =>
        storage.Set(Key(page), RunnerJson.Serialize(settings));

    /// <summary>
    /// What this browser holds of every page, as a settings file without the Settings page: the remembered settings, or the
    /// example where a page has none.
    /// </summary>
    public SettingsFile Pages()
    {
        var examples = SettingsFile.Examples();
        return new SettingsFile
        {
            CompoundInterest = Load(KeyOf(SettingsPart.CompoundInterest), () => examples.CompoundInterest!),
            Mortgage = Load(KeyOf(SettingsPart.Mortgage), () => examples.Mortgage!),
            Pension = Load(KeyOf(SettingsPart.Pension), () => examples.Pension!),
            Loan = Load(KeyOf(SettingsPart.Loan), () => examples.Loan!),
            Plan = Load(KeyOf(SettingsPart.Plan), () => examples.Plan!),
        };
    }

    /// <summary>Remembers the pages a settings file holds, as an import or its undo does; the others stay as they are.</summary>
    public void SavePages(SettingsFile file)
    {
        if (file.CompoundInterest is { } compoundInterest)
        {
            Save(KeyOf(SettingsPart.CompoundInterest), compoundInterest);
        }

        if (file.Mortgage is { } mortgage)
        {
            Save(KeyOf(SettingsPart.Mortgage), mortgage);
        }

        if (file.Pension is { } pension)
        {
            Save(KeyOf(SettingsPart.Pension), pension);
        }

        if (file.Loan is { } loan)
        {
            Save(KeyOf(SettingsPart.Loan), loan);
        }

        if (file.Plan is { } plan)
        {
            Save(KeyOf(SettingsPart.Plan), plan);
        }
    }

    private static string Key(string page) => $"interestengine.settings.{page}";
}
