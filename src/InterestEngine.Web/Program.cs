using InterestEngine.Web;
using InterestEngine.Web.Browser;
using InterestEngine.Web.Localization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The language is the culture index.html started the runtime in; amounts follow it. Short strings use English as the
// key (UiText), the long texts have named keys (ContentText).
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

// Everything the site remembers stays in the browser's own storage: there is no server to send it to.
builder.Services.AddSingleton<BrowserStorage>();
builder.Services.AddSingleton<SettingsStore>();
builder.Services.AddSingleton<SharedSettings>();
builder.Services.AddSingleton<DeviceSpeed>();
builder.Services.AddSingleton<ThemePreference>();
builder.Services.AddSingleton<LanguagePreference>();

await builder.Build().RunAsync();
