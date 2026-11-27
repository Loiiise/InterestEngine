using System.Text.Json;
using InterestEngine.Runner;

namespace InterestEngine.Web.Browser;

/// <summary>
/// Every page remembers its inputs in this browser, as the versioned JSON of its settings. Results are never remembered:
/// a returning visitor finds their numbers filled in and the page waiting for Calculate.
/// </summary>
public sealed class SettingsStore(BrowserStorage storage)
{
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

    private static string Key(string page) => $"interestengine.settings.{page}";
}
