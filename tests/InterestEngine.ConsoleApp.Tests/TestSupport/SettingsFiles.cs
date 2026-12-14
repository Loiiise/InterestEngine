using InterestEngine.Data;

namespace InterestEngine.ConsoleApp.Tests.TestSupport;

/// <summary>Settings files to run, made with the Runner the way the website's Export page makes them.</summary>
internal static class SettingsFiles
{
    /// <summary>The name of the file <see cref="Six"/> is written to.</summary>
    public const string Name = "my-settings.json";

    /// <summary>
    /// The website's examples with only the shared settings and the engine of a kind: the inflation and tax setting it uses
    /// come with it.
    /// </summary>
    public static SettingsFile WithEngine(EngineKind kind) =>
        SettingsFile.Examples().Only([SettingsItem.General, SettingsItem.Engine(kind, SettingsNames.English.Engine(kind))]);

    /// <summary>The first engine of a kind in a file, to change.</summary>
    public static TSettings Engine<TSettings>(this SettingsFile file)
        where TSettings : IEngineSettings =>
        file.Engines.All.OfType<TSettings>().First();

    /// <summary>
    /// What the website shows after importing a whole file over its own settings: the first engine of a kind, with the
    /// shared settings and the inflation and tax setting it takes.
    /// </summary>
    public static TSettings Imported<TSettings>(SettingsFile file)
        where TSettings : IEngineSettings
    {
        var website = SettingsFile.Examples();
        website.Engines = new();
        var here = file.ImportInto(website, file.Items);
        return (TSettings)here.Resolve(here.Engines.All.OfType<TSettings>().First());
    }

    /// <summary>
    /// The file of the design's examples: six engines (Compound interest, Mortgage, Mortgage 2, Pension, Loan and Plan),
    /// three tax settings (Netherlands (newest), Germany 2025 and Belgium 2026) and two inflation settings (Dutch history,
    /// and Sticky high prices at 3% to 6%). Mortgage 2 borrows 250,000 and uses Germany 2025 and Sticky high prices; every
    /// other engine uses the first of each list.
    /// </summary>
    public static SettingsFile Six()
    {
        var file = SettingsFile.Examples();
        file.AddTaxSetting(TaxChoice.Of(Country.Germany, 2025));
        file.AddTaxSetting(TaxChoice.Of(Country.Belgium, 2026));
        var sticky = file.AddInflationSetting();
        file.Rename(SettingsItem.Inflation(sticky.Name), "Sticky high prices");
        sticky.Inflation = Expected.Range(0.03m, 0.06m);
        var second = (MortgageSettings)file.AddEngine(EngineKind.Mortgage);
        second.Amount = 250_000m;
        second.InflationSetting = "Sticky high prices";
        second.TaxSetting = "Germany 2025";
        file.Apply(second);
        return file;
    }

    /// <summary>Each run of a set as its engine, tax setting and inflation setting, split by bars.</summary>
    public static List<string> Runs(RunSet set) =>
        [.. set.Runs.Select(run => $"{run.EngineName} | {run.TaxSettingName} | {run.InflationSettingName}")];
}
