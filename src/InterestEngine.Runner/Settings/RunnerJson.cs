using System.Text.Json.Serialization;

namespace InterestEngine.Runner;

/// <summary>
/// Writes and reads settings as JSON: what the browser remembers, and later what export and import use. The JSON carries
/// the <see cref="IEngineSettings.Version"/> of its format, writes choices by name and leaves out what is worked out
/// (such as a rate's expected value).
/// </summary>
public static class RunnerJson
{
    /// <summary>The version of the settings format this library writes.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Writes the settings as JSON.</summary>
    /// <typeparam name="TSettings">The settings of one engine page.</typeparam>
    /// <param name="settings">The settings to write.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public static string Serialize<TSettings>(TSettings settings)
        where TSettings : class, IEngineSettings =>
        throw new NotImplementedException();

    /// <summary>Reads settings written by <see cref="Serialize{TSettings}"/>.</summary>
    /// <typeparam name="TSettings">The settings of one engine page.</typeparam>
    /// <param name="json">The JSON.</param>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    /// <exception cref="System.Text.Json.JsonException">The JSON isn't settings of that page.</exception>
    /// <exception cref="NotSupportedException">The JSON has a later version than <see cref="CurrentVersion"/>.</exception>
    public static TSettings Deserialize<TSettings>(string json)
        where TSettings : class, IEngineSettings =>
        throw new NotImplementedException();
}

/// <summary>The generated JSON code for every settings class, so nothing needs reflection at run time.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(CompoundInterestSettings))]
[JsonSerializable(typeof(LoanSettings))]
[JsonSerializable(typeof(MortgageSettings))]
[JsonSerializable(typeof(PensionSettings))]
internal sealed partial class RunnerJsonContext : JsonSerializerContext;
