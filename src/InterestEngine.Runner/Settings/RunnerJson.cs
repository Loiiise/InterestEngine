using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace InterestEngine.Runner;

/// <summary>
/// Writes and reads settings as JSON: what the browser remembers, and later what export and import use. That is the
/// settings of every page, the <see cref="GeneralSettings"/> and the presets of one's own (<see cref="OwnTaxPresets"/>).
/// The JSON carries the <see cref="ISettings.Version"/> of its format, writes choices by name and leaves out what is worked
/// out (such as a rate's expected value).
/// </summary>
public static class RunnerJson
{
    /// <summary>The version of the settings format this library writes.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Writes the settings as JSON.</summary>
    /// <typeparam name="TSettings">The settings of one engine page, the general settings or the presets of one's own.</typeparam>
    /// <param name="settings">The settings to write.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public static string Serialize<TSettings>(TSettings settings)
        where TSettings : class, ISettings
    {
        ArgumentNullException.ThrowIfNull(settings);
        return JsonSerializer.Serialize(settings, TypeInfo<TSettings>());
    }

    /// <summary>Reads settings written by <see cref="Serialize{TSettings}"/>.</summary>
    /// <typeparam name="TSettings">The settings of one engine page, the general settings or the presets of one's own.</typeparam>
    /// <param name="json">The JSON.</param>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    /// <exception cref="System.Text.Json.JsonException">The JSON isn't settings of that page.</exception>
    /// <exception cref="NotSupportedException">The JSON has a later version than <see cref="CurrentVersion"/>.</exception>
    public static TSettings Deserialize<TSettings>(string json)
        where TSettings : class, ISettings
    {
        ArgumentNullException.ThrowIfNull(json);
        var settings = JsonSerializer.Deserialize(json, TypeInfo<TSettings>())
            ?? throw new JsonException("The JSON holds no settings.");
        if (settings.Version > CurrentVersion)
        {
            throw new NotSupportedException(
                $"The settings have version {settings.Version}, and this library reads up to version {CurrentVersion}.");
        }

        return settings;
    }

    /// <summary>The generated JSON code of a settings class.</summary>
    private static JsonTypeInfo<TSettings> TypeInfo<TSettings>()
        where TSettings : class, ISettings =>
        RunnerJsonContext.Default.GetTypeInfo(typeof(TSettings)) as JsonTypeInfo<TSettings>
            ?? throw new NotSupportedException($"{typeof(TSettings).Name} isn't settings this library writes.");
}

/// <summary>The generated JSON code for every settings class, so nothing needs reflection at run time.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(CompoundInterestSettings))]
[JsonSerializable(typeof(LoanSettings))]
[JsonSerializable(typeof(MortgageSettings))]
[JsonSerializable(typeof(PensionSettings))]
[JsonSerializable(typeof(PlanSettings))]
[JsonSerializable(typeof(GeneralSettings))]
[JsonSerializable(typeof(OwnTaxPresets))]
internal sealed partial class RunnerJsonContext : JsonSerializerContext;
