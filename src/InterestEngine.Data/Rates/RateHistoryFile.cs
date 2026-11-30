using System.Text.Json;
using System.Text.Json.Serialization;

namespace InterestEngine.Data.Rates;

/// <summary>A country's file: its series, one per kind of rate.</summary>
internal sealed class RateHistoryFile
{
    /// <summary>The country, which must be the one the file is named after.</summary>
    public Country Country { get; set; }

    /// <summary>The date the figures were known on: when they were downloaded.</summary>
    public DateOnly KnownOn { get; set; }

    /// <summary>The series, one per kind of rate.</summary>
    public List<RateHistoryFileSeries> Series { get; set; } = [];

    /// <summary>Reads a country's file.</summary>
    /// <exception cref="JsonException">The file isn't valid, or holds a property the format doesn't have.</exception>
    public static RateHistoryFile Read(Stream stream) =>
        JsonSerializer.Deserialize(stream, RateHistoryJsonContext.Default.RateHistoryFile)
            ?? throw new JsonException("The file holds no rates.");
}

/// <summary>One series in a country's file, as it is written there.</summary>
internal sealed class RateHistoryFileSeries
{
    /// <summary>The kind of rate.</summary>
    public RateKind Kind { get; set; }

    /// <summary>Where the figures come from.</summary>
    public List<Source> Sources { get; set; } = [];

    /// <summary>What the series is, and what it approximates.</summary>
    public List<LocalizedText> Notes { get; set; } = [];

    /// <summary>The yearly rates, oldest first.</summary>
    public List<YearRate> Years { get; set; } = [];
}

/// <summary>
/// The generated JSON code for the files, so reading them needs no reflection, compiled ahead of time in WebAssembly too.
/// Written as the tax files are: names in camelCase, choices by name, and a property the format doesn't have refused.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(RateHistoryFile))]
internal sealed partial class RateHistoryJsonContext : JsonSerializerContext;
