using Microsoft.JSInterop;

namespace InterestEngine.Web.Browser;

/// <summary>
/// The browser's own storage (<c>localStorage</c>), called in-process, as WebAssembly runs on the page's thread. A browser
/// may refuse storage, in a private window for example; then nothing is remembered and nothing breaks.
/// </summary>
public sealed class BrowserStorage(IJSRuntime js)
{
    private IJSInProcessRuntime Js => (IJSInProcessRuntime)js;

    /// <summary>The value under the key, or <see langword="null"/> when there is none or storage is refused.</summary>
    public string? Get(string key)
    {
        try
        {
            return Js.Invoke<string?>("interestEngine.storage.get", key);
        }
        catch (JSException)
        {
            return null;
        }
    }

    /// <summary>Stores the value under the key, if the browser lets it.</summary>
    public void Set(string key, string value)
    {
        try
        {
            Js.InvokeVoid("interestEngine.storage.set", key, value);
        }
        catch (JSException)
        {
            // Storage refused or full: the site works on, it just won't remember.
        }
    }

    /// <summary>Forgets the value under the key.</summary>
    public void Remove(string key)
    {
        try
        {
            Js.InvokeVoid("interestEngine.storage.remove", key);
        }
        catch (JSException)
        {
            // Nothing to forget then.
        }
    }

    /// <summary>
    /// How often the page has gone out of sight, such as behind another tab; −1 while it is. A hidden page is slowed
    /// down, so a calculation only says how fast this device is when the count stayed the same.
    /// </summary>
    public int TimesHidden()
    {
        try
        {
            return Js.Invoke<int>("interestEngine.timesHidden");
        }
        catch (JSException)
        {
            return -1;
        }
    }

    /// <summary>Loads the site again, to start it in another language.</summary>
    public void Reload() => Js.InvokeVoid("interestEngine.reload");

    /// <summary>Hands the visitor a text file, made right here: there is no server to fetch it from.</summary>
    public void SaveFile(string fileName, string contents, string contentType) =>
        Js.InvokeVoid("interestEngine.saveFile", fileName, contents, contentType);
}
