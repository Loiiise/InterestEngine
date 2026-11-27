using InterestEngine.Web.Browser;

namespace InterestEngine.Web.Localization;

/// <summary>
/// Remembers the language picked at the foot of the menu. The script in index.html reads it before the runtime starts,
/// as the runtime runs in one culture from start to end; so a new choice reloads the site.
/// </summary>
public sealed class LanguagePreference(BrowserStorage storage)
{
    /// <summary>Also read in index.html; the two have to agree.</summary>
    public const string StorageKey = "interestengine.language";

    /// <summary>Stores the choice and reloads the site in it. The inputs are remembered already, the results aren't.</summary>
    public void Choose(string code)
    {
        if (!UiLanguage.IsSupported(code) || code == UiLanguage.Current)
        {
            return;
        }

        storage.Set(StorageKey, code);
        storage.Reload();
    }
}
