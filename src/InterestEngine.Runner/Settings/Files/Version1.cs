using InterestEngine.Core;
using InterestEngine.Data;
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// The shared settings as version 1 of a settings file wrote them (<c>general</c>), only to read such a file
/// (<see cref="SettingsFile.Read"/>): the inflation, the movement, the currency and the tax rules were shared then.
/// </summary>
internal sealed class Version1General
{
    /// <summary>The version of the format.</summary>
    public int Version { get; set; } = 1;

    /// <summary>The calendar year the calculations started in.</summary>
    public int StartYear { get; set; } = 2026;

    /// <summary>The currency of every amount.</summary>
    public Currency Currency { get; set; } = Currency.EUR;

    /// <summary>Inflation per year.</summary>
    public RateSetting Inflation { get; set; } = HistoryDefaults.Inflation();

    /// <summary>The random futures, with how the rates moved in them.</summary>
    public ScenarioSettings Scenarios { get; set; } = new();

    /// <summary>The random futures a plan took.</summary>
    public int PlanRuns { get; set; } = PlanSettings.DefaultRuns;

    /// <summary>Where the tax rules came from.</summary>
    public Version1TaxChoice TaxChoice { get; set; } = new();

    /// <summary>The tax rules; <see langword="null"/> when the file named them by where they came from.</summary>
    public TaxSystemData? TaxRules { get; set; }

    /// <summary>The history the rates were suggested from.</summary>
    public HistoryChoice History { get; set; } = new();

    /// <summary>Whether the tax rules were changed since they were taken from <see cref="TaxChoice"/>.</summary>
    public bool TaxRulesChanged { get; set; }
}

/// <summary>Where tax rules came from in version 1: a country's figures, a preset of one's own, or blank rules.</summary>
internal sealed class Version1TaxChoice
{
    /// <summary>The kind of preset.</summary>
    public Version1TaxChoiceKind Kind { get; set; } = Version1TaxChoiceKind.Country;

    /// <summary>The country, for a country's figures.</summary>
    public Country Country { get; set; } = Country.Netherlands;

    /// <summary>The year of the figures; <see langword="null"/> for the newest.</summary>
    public int? Year { get; set; }

    /// <summary>The name of the preset of one's own.</summary>
    public string? Name { get; set; }

    /// <summary>The figures of version 2 this choice names: a country's, or blank for blank rules and a preset of one's own.</summary>
    public TaxChoice ToChoice() =>
        Kind == Version1TaxChoiceKind.Country ? new TaxChoice { Country = Country, Year = Year } : TaxChoice.Blank();
}

/// <summary>The kinds of <see cref="Version1TaxChoice"/>.</summary>
internal enum Version1TaxChoiceKind
{
    /// <summary>A country's figures.</summary>
    Country,

    /// <summary>A preset of one's own.</summary>
    Own,

    /// <summary>Blank rules.</summary>
    Blank,
}

/// <summary>The presets of one's own as version 1 of a settings file wrote them (<c>taxPresets</c>).</summary>
internal sealed class Version1Presets
{
    /// <summary>The version of the format.</summary>
    public int Version { get; set; } = 1;

    /// <summary>The presets, in the order they were saved.</summary>
    public List<Version1Preset> Presets { get; set; } = [];
}

/// <summary>A preset of one's own in version 1: tax rules saved under a name. Version 2 makes it a tax setting.</summary>
internal sealed class Version1Preset
{
    /// <summary>The name.</summary>
    public string Name { get; set; } = "";

    /// <summary>The preset it was made from; <see langword="null"/> when it began blank.</summary>
    public Version1TaxChoice? BasedOn { get; set; }

    /// <summary>The date it was last saved on.</summary>
    public DateOnly Saved { get; set; }

    /// <summary>The rules.</summary>
    public TaxSystemData Rules { get; set; } = new();
}
