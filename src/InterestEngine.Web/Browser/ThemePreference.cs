using Microsoft.JSInterop;

namespace InterestEngine.Web.Browser;

/// <summary>
/// Light or dark. The script in index.html picks it before anything is drawn (the stored choice, or else the device's
/// setting), so a dark page never flashes white; the switch changes and remembers it.
/// </summary>
public sealed class ThemePreference(IJSRuntime js)
{
    private IJSInProcessRuntime Js => (IJSInProcessRuntime)js;

    /// <summary>Whether the dark theme is on.</summary>
    public bool IsDark => Js.Invoke<string>("interestEngine.theme.get") == "dark";

    /// <summary>Switches the theme and remembers it.</summary>
    public void Set(bool dark) => Js.InvokeVoid("interestEngine.theme.set", dark ? "dark" : "light");
}
