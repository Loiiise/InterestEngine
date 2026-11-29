using System.Text.Json;
using System.Text.Json.Serialization;

namespace InterestEngine.Data.TaxSystems;

/// <summary>A country's file: its versions, oldest first.</summary>
internal sealed class TaxSystemFile
{
    /// <summary>The country, which must be the one the file is named after.</summary>
    public Country Country { get; set; }

    /// <summary>The versions, one per year of figures, oldest first.</summary>
    public List<TaxSystemFileVersion> Versions { get; set; } = [];

    /// <summary>Reads a country's file.</summary>
    /// <exception cref="JsonException">The file isn't valid, or holds a property the format doesn't have.</exception>
    public static TaxSystemFile Read(Stream stream) =>
        JsonSerializer.Deserialize(stream, TaxSystemJsonContext.Default.TaxSystemFile)
            ?? throw new JsonException("The file holds no tax systems.");
}

/// <summary>One version in a country's file, as it is written there.</summary>
internal sealed class TaxSystemFileVersion
{
    /// <summary>The calendar year of the figures.</summary>
    public int Year { get; set; }

    /// <summary>The date the figures were known on.</summary>
    public DateOnly KnownOn { get; set; }

    /// <summary>Where the figures come from.</summary>
    public List<TaxSource> Sources { get; set; } = [];

    /// <summary>What the version holds.</summary>
    public List<LocalizedText> Notes { get; set; } = [];

    /// <summary>What the version leaves out.</summary>
    public List<LocalizedText> LeftOut { get; set; } = [];

    /// <summary>The rules.</summary>
    public TaxSystemData Rules { get; set; } = new();
}

/// <summary>
/// The generated JSON code for the files, so reading them needs no reflection, compiled ahead of time in WebAssembly too.
/// The names are camelCase and the choices are written by name, as the Runner writes settings; a property the format
/// doesn't have is refused, so a typing error in a file doesn't pass unnoticed.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(TaxSystemFile))]
internal sealed partial class TaxSystemJsonContext : JsonSerializerContext;
