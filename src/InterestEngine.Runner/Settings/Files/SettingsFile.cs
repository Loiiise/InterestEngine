using System.Buffers;
using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using InterestEngine.Core;
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// Everything a visitor set, to keep, to take to another device or to run in the console app: the shared settings, lists of
/// inflation settings and tax settings, and lists of engines of every kind, each item under a name. As a file
/// (<see cref="ToJson"/>) or as what a link carries (<see cref="ToLinkData"/>). Every item is optional: a file holds the
/// items chosen when it was exported (<see cref="Only(IEnumerable{SettingsItem})"/>).
/// </summary>
/// <remarks>
/// <para>
/// An engine names the inflation setting and the tax setting it uses, so one setting can serve many engines, and a command
/// can run an engine with each of them (<see cref="Runs"/>). Before an engine is checked or calculated it takes copies of
/// the shared settings and of the settings it names (<see cref="Apply"/>), so its settings stay a whole description of its
/// calculation.
/// </para>
/// <para>
/// Results aren't in it: a page or the console app calculates them again. The random futures take the same seed, so they
/// usually come out the same, unless the program changed in between.
/// </para>
/// <para>
/// Everything is written once. An engine leaves out what it takes from its settings; a tax setting is written whole, so the
/// file runs the rules it was written with on any version that reads it. The file carries a marker (<see cref="Format"/>)
/// and the version of its format (<see cref="RunnerJson.CurrentVersion"/>), and every item is read on its own
/// (<see cref="Read"/>), so a damaged item, or one written by a later version, doesn't keep the others from being imported.
/// Files of version 1, which held one of everything, still read.
/// </para>
/// </remarks>
public sealed class SettingsFile
{
    /// <summary>The marker every settings file carries (<c>"format"</c>), which tells it apart from other JSON.</summary>
    public const string Format = "interestengine.settings";

    /// <summary>
    /// The longest file, in characters, that is read: 5 MB, far above a real one, so a wrong file can't hold up the page. A
    /// link may not unpack to more either.
    /// </summary>
    public const int MaximumLength = 5 * 1024 * 1024;

    private const string FormatKey = "format";
    private const string VersionKey = "version";
    private const string ExportedOnKey = "exportedOn";
    private const string GeneralKey = "general";
    private const string InflationSettingsKey = "inflationSettings";
    private const string TaxSettingsKey = "taxSettings";
    private const string EnginesKey = "engines";
    private const string EngineKey = "engine";
    private const string NameKey = "name";
    private const string RulesKey = "rules";
    private const string InflationSettingKey = "inflationSetting";
    private const string TaxSettingKey = "taxSetting";
    private const string Version1PresetsKey = "taxPresets";
    private const string Version1PagesKey = "pages";
    private const string Version1TaxRulesKey = "taxRules";
    private const string DayFormat = "yyyy-MM-dd";

    /// <summary>The kinds of engine, with the part they make and the name the file writes them under, in their order.</summary>
    private static readonly (EngineKind Kind, SettingsPart Part, string Key)[] Kinds =
    [
        (EngineKind.CompoundInterest, SettingsPart.CompoundInterest, "compoundInterest"),
        (EngineKind.Mortgage, SettingsPart.Mortgage, "mortgage"),
        (EngineKind.Pension, SettingsPart.Pension, "pension"),
        (EngineKind.Loan, SettingsPart.Loan, "loan"),
        (EngineKind.Plan, SettingsPart.Plan, "plan"),
    ];

    /// <summary>What an engine leaves out, by the names the JSON gives them: what it takes from its settings.</summary>
    private static readonly string[] Applied =
    [
        .. new[] { nameof(IEngineSettings.StartYear), nameof(IEngineSettings.Inflation), nameof(IEngineSettings.Scenarios), nameof(ITaxedSettings.TaxRules) }
            .Select(JsonNamingPolicy.CamelCase.ConvertName),
    ];

    /// <summary>What an item of a list is, apart from its name and the settings it names: what tells the example.</summary>
    private static readonly string[] Naming = [NameKey, InflationSettingKey, TaxSettingKey];

    /// <summary>A file may have been edited by hand, so it may hold comments and trailing commas.</summary>
    private static readonly JsonDocumentOptions HandWritten = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>
    /// A file is read more strictly than what the browser remembers: nothing (<c>null</c>) where a value is needed makes its
    /// item damaged, instead of a page that breaks later. An item's kind may stand anywhere in it, as a hand might put it.
    /// </summary>
    private static readonly JsonSerializerOptions Strict = new(RunnerJsonContext.Default.Options)
    {
        RespectNullableAnnotations = true,
        AllowOutOfOrderMetadataProperties = true,
    };

    /// <summary>A file is meant to be read: indented, and letters such as the é in a name stay as they are.</summary>
    private static readonly JsonWriterOptions Indented = new()
    {
        Indented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>A link and a comparison take the same JSON without spaces.</summary>
    private static readonly JsonWriterOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>What a link unpacks to must be text, or it isn't a settings file.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// The names the file gives what it makes (<see cref="AddEngine"/>, <see cref="Copy(SettingsItem)"/>,
    /// <see cref="PickFigures"/>); English unless set. They aren't written in the file.
    /// </summary>
    public SettingsNames Names { get; set; } = SettingsNames.English;

    /// <summary>The day the file was exported; <see langword="null"/> when it doesn't say.</summary>
    public DateOnly? ExportedOn { get; set; }

    /// <summary>The shared settings; <see langword="null"/> when the file doesn't hold them.</summary>
    public GeneralSettings? General { get; set; }

    /// <summary>The inflation settings, in the order of the list; the first is the one a new engine takes.</summary>
    public List<InflationSetting> InflationSettings { get; set; } = [];

    /// <summary>The tax settings, in the order of the list; the first is the one a new engine takes.</summary>
    public List<TaxSetting> TaxSettings { get; set; } = [];

    /// <summary>The engines, a list per kind.</summary>
    public EngineLists Engines { get; set; } = new();

    /// <summary>
    /// Every item it holds, in the order of <see cref="SettingsPart"/> and of each list: the shared settings when they're
    /// set, then every inflation setting, every tax setting, and every engine, kind by kind.
    /// </summary>
    public IReadOnlyList<SettingsItem> Items
    {
        get
        {
            var items = new List<SettingsItem>();
            if (General is not null)
            {
                items.Add(SettingsItem.General);
            }

            items.AddRange(InflationSettings.Select(setting => SettingsItem.Inflation(setting.Name)));
            items.AddRange(TaxSettings.Select(setting => SettingsItem.Tax(setting.Name)));
            items.AddRange(Engines.All.Select(SettingsItem.Engine));
            return items;
        }
    }

    /// <summary>The parts it holds items of, in the order of <see cref="SettingsPart"/>.</summary>
    public IReadOnlyList<SettingsPart> Parts => [.. Items.Select(item => item.Part).Distinct()];

    /// <summary>
    /// Whether the file was read from version 1, whose engines took the shared settings of the device they were imported on
    /// (<see cref="ImportInto"/>).
    /// </summary>
    private bool FromVersion1 { get; init; }

    /// <summary>
    /// What a new visitor has: the default shared settings, one inflation setting and one tax setting with their defaults,
    /// and one engine of every kind, each its page's example, named after its page and using those two settings.
    /// </summary>
    /// <param name="names">The names to give them; English unless given.</param>
    public static SettingsFile Examples(SettingsNames? names = null)
    {
        names ??= SettingsNames.English;
        var tax = new TaxSetting();
        tax.Name = names.Tax(tax.BasedOn);
        var file = new SettingsFile
        {
            Names = names,
            General = new GeneralSettings(),
            InflationSettings = [new InflationSetting { Name = names.Inflation }],
            TaxSettings = [tax],
        };
        foreach (var kind in Enum.GetValues<EngineKind>())
        {
            file.AddEngine(kind);
        }

        return file;
    }

    /// <summary>
    /// A copy with only the chosen items, of those it holds, and the inflation and tax settings the chosen engines use, so the
    /// copy runs on its own: what an export writes.
    /// </summary>
    /// <param name="items">The items to keep.</param>
    /// <returns>A file of settings of its own, so changing one leaves the other as it is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    public SettingsFile Only(IEnumerable<SettingsItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var chosen = items.ToList();
        bool Chosen(SettingsPart part, string? name) =>
            chosen.Exists(item => item.Part == part && (part == SettingsPart.General || SettingsNames.Same(item.Name, name)));

        var engines = Engines.All.Where(engine => Chosen(SettingsParts.Of(engine.Engine), engine.Name)).ToList();
        var inflations = engines.Select(engine => engine.InflationSetting).ToList();
        var taxes = engines.OfType<ITaxedSettings>().Select(engine => engine.TaxSetting).ToList();
        return new SettingsFile
        {
            Names = Names,
            ExportedOn = ExportedOn,
            FromVersion1 = FromVersion1,
            General = General is not null && Chosen(SettingsPart.General, null) ? Copy(General) : null,
            InflationSettings =
            [
                .. InflationSettings
                    .Where(setting => Chosen(SettingsPart.InflationSettings, setting.Name) || inflations.Exists(name => SettingsNames.Same(name, setting.Name)))
                    .Select(setting => Copy(setting)),
            ],
            TaxSettings =
            [
                .. TaxSettings
                    .Where(setting => Chosen(SettingsPart.TaxSettings, setting.Name) || taxes.Exists(name => SettingsNames.Same(name, setting.Name)))
                    .Select(setting => Copy(setting)),
            ],
            Engines = Copied(engines.Contains),
        };
    }

    /// <summary>A copy with every item of the chosen parts, and the settings their engines use.</summary>
    /// <param name="parts">The parts to keep.</param>
    /// <returns>A file of settings of its own, so changing one leaves the other as it is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parts"/> is <see langword="null"/>.</exception>
    public SettingsFile Only(IEnumerable<SettingsPart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var chosen = parts.ToHashSet();
        return Only(Items.Where(item => chosen.Contains(item.Part)));
    }

    /// <summary>
    /// The file: JSON, indented so it can be read and compared, with the marker, the version and the items it holds. An
    /// engine leaves out what it takes from its settings.
    /// </summary>
    public string ToJson() => Write(ToNode(), Indented);

    /// <summary>
    /// What a link carries, after <c>#settings=</c>: the same JSON as <see cref="ToJson"/>, written compactly, compressed
    /// (Deflate) and in base64url, so it can stand in a link as it is.
    /// </summary>
    public string ToLinkData()
    {
        using var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.SmallestSize))
        {
            deflate.Write(Encoding.UTF8.GetBytes(Write(ToNode(), Compact)));
        }

        return Base64Url.EncodeToString(packed.ToArray());
    }

    /// <summary>
    /// Reads a file written by <see cref="ToJson"/>, item by item. An item that can't be read is reported with why, and the
    /// others can still be imported. A setting the file doesn't hold keeps its default, and a part this program doesn't know
    /// is passed over. A file of version 1 is converted: each page becomes an engine named after its page, the shared
    /// inflation and movement an inflation setting, and the rules in use and every preset of one's own a tax setting.
    /// Nothing is imported yet.
    /// </summary>
    /// <param name="json">The file's contents.</param>
    /// <param name="names">The names the file gives what it makes, also when it converts a file of version 1.</param>
    /// <returns>
    /// What could be read: the whole file has a problem (<see cref="SettingsImport.Problem"/>) when it is too large, isn't a
    /// settings file of this program, or was written by a later version.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    public static SettingsImport Read(string json, SettingsNames? names = null)
    {
        ArgumentNullException.ThrowIfNull(json);
        names ??= SettingsNames.English;
        if (json.Length > MaximumLength)
        {
            return new SettingsImport(ImportProblem.TooLarge);
        }

        try
        {
            if (JsonNode.Parse(json, documentOptions: HandWritten) is not JsonObject file || !IsText(file[FormatKey], Format))
            {
                return new SettingsImport(ImportProblem.NotSettings);
            }

            switch (VersionProblem(file))
            {
                case ImportProblem.LaterVersion:
                    return new SettingsImport(ImportProblem.LaterVersion);
                case not null:
                    return new SettingsImport(ImportProblem.NotSettings);
            }

            var problems = new List<ItemProblem>();
            var read = VersionOf(file) == 1 ? ReadVersion1(file, names, problems) : ReadVersion2(file, names, problems);
            return new SettingsImport(read, problems);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or InvalidOperationException or FormatException)
        {
            // Not JSON, or an outline no settings file has, such as a name given twice.
            return new SettingsImport(ImportProblem.NotSettings);
        }
    }

    /// <summary>
    /// Reads what a link carries (<see cref="ToLinkData"/>), as <see cref="Read"/> reads a file. Data that isn't base64url
    /// or can't be unpacked isn't settings; data that unpacks to more than <see cref="MaximumLength"/> is too large.
    /// </summary>
    /// <param name="data">What the link carries after <c>#settings=</c>.</param>
    /// <param name="names">The names the file gives what it makes, also when it converts a file of version 1.</param>
    /// <exception cref="ArgumentNullException"><paramref name="data"/> is <see langword="null"/>.</exception>
    public static SettingsImport ReadLinkData(string data, SettingsNames? names = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length > MaximumLength)
        {
            return new SettingsImport(ImportProblem.TooLarge);
        }

        try
        {
            using var deflate = new DeflateStream(new MemoryStream(Base64Url.DecodeFromChars(data)), CompressionMode.Decompress);
            using var unpacked = new MemoryStream();
            var buffer = new byte[64 * 1024];
            int count;
            while ((count = deflate.Read(buffer)) > 0)
            {
                unpacked.Write(buffer, 0, count);
                if (unpacked.Length > MaximumLength)
                {
                    // A few kilobytes can unpack to gigabytes; stop at what a file may hold.
                    return new SettingsImport(ImportProblem.TooLarge);
                }
            }

            return Read(StrictUtf8.GetString(unpacked.GetBuffer(), 0, (int)unpacked.Length), names);
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or DecoderFallbackException)
        {
            return new SettingsImport(ImportProblem.NotSettings);
        }
    }

    /// <summary>
    /// For each item this file holds, what importing it would do to <paramref name="here"/>, in the order of
    /// <see cref="Items"/>. An item of a list meets the one here with the same name (<see cref="SettingsNames.Same"/>).
    /// </summary>
    /// <param name="here">What this device has.</param>
    /// <exception cref="ArgumentNullException"><paramref name="here"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<ItemComparison> CompareWith(SettingsFile here)
    {
        ArgumentNullException.ThrowIfNull(here);
        var comparisons = new List<ItemComparison>();
        if (General is not null)
        {
            comparisons.Add(Compared(SettingsItem.General, Node(General), here.General is null ? null : Node(here.General), Node(new GeneralSettings())));
        }

        comparisons.AddRange(InflationSettings.Select(setting => Compared(
            SettingsItem.Inflation(setting.Name),
            Node(setting),
            here.FindInflationSetting(setting.Name) is { } other ? Node(other) : null,
            Node(new InflationSetting()))));
        comparisons.AddRange(TaxSettings.Select(setting => Compared(
            SettingsItem.Tax(setting.Name),
            Node(setting),
            here.FindTaxSetting(setting.Name) is { } other ? Node(other) : null,
            Node(new TaxSetting()))));
        comparisons.AddRange(Engines.All.Select(engine => Compared(
            SettingsItem.Engine(engine),
            EngineNode(engine),
            here.Engines.Find(engine.Name) is { } other ? EngineNode(other) : null,
            EngineNode(NewEngine(engine.Engine)))));
        return comparisons;
    }

    /// <summary>
    /// What this device has after importing the chosen items of this file. The shared settings replace those here. An item
    /// of a list replaces the one here with the same name, where it is, or is added at the end of its list; a chosen engine
    /// brings the inflation and tax settings it uses. A tax setting whose rules differ from what its figures give now counts
    /// as changed, so it keeps the file's rules. Every engine then takes its settings as they are after the import
    /// (<see cref="Apply"/>). An item not chosen, or not in this file, stays as it is.
    /// </summary>
    /// <remarks>
    /// An engine from a file of version 1 that held only pages names no settings, as it took the shared settings of the
    /// device it was imported on: it takes the first of each list here.
    /// </remarks>
    /// <param name="here">What this device has; it isn't changed.</param>
    /// <param name="items">The items to import.</param>
    /// <returns>A new file of settings of its own: nothing in it is shared with this file or with <paramref name="here"/>.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public SettingsFile ImportInto(SettingsFile here, IEnumerable<SettingsItem> items)
    {
        ArgumentNullException.ThrowIfNull(here);
        ArgumentNullException.ThrowIfNull(items);
        var incoming = Only(items);
        var result = here.Only(here.Items);
        if (incoming.General is not null)
        {
            result.General = incoming.General;
        }

        foreach (var setting in incoming.InflationSettings)
        {
            Join(result.InflationSettings, setting, setting.Name);
        }

        foreach (var setting in incoming.TaxSettings)
        {
            if (!setting.Changed && !TaxFigures.FollowsFigures(setting))
            {
                setting.Changed = true;
            }

            Join(result.TaxSettings, setting, setting.Name);
        }

        foreach (var engine in incoming.Engines.All)
        {
            if (FromVersion1)
            {
                engine.InflationSetting ??= result.InflationSettings.FirstOrDefault()?.Name;
                if (engine is ITaxedSettings taxed)
                {
                    taxed.TaxSetting ??= result.TaxSettings.FirstOrDefault()?.Name;
                }
            }

            result.Join(engine);
        }

        foreach (var engine in result.Engines.All)
        {
            result.Apply(engine);
        }

        return result;
    }

    /// <summary>The inflation setting with a name (<see cref="SettingsNames.Same"/>); <see langword="null"/> when there's none.</summary>
    /// <param name="name">The name.</param>
    public InflationSetting? FindInflationSetting(string? name) =>
        InflationSettings.Find(setting => SettingsNames.Same(setting.Name, name));

    /// <summary>The tax setting with a name (<see cref="SettingsNames.Same"/>); <see langword="null"/> when there's none.</summary>
    /// <param name="name">The name.</param>
    public TaxSetting? FindTaxSetting(string? name) => TaxSettings.Find(setting => SettingsNames.Same(setting.Name, name));

    /// <summary>
    /// Adds an engine of a kind at the end of its list: its page's example, named after its page with the lowest free number
    /// when that's taken (<see cref="NextName"/>), using the first inflation setting and, when it can pay taxes, the first tax
    /// setting, which it takes (<see cref="Apply"/>).
    /// </summary>
    /// <param name="kind">The kind of engine.</param>
    /// <returns>The engine added.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The kind isn't a defined value.</exception>
    public IEngineSettings AddEngine(EngineKind kind)
    {
        var engine = NewEngine(kind);
        engine.Name = NextName(SettingsParts.Of(kind), Names.Engine(kind));
        engine.InflationSetting = InflationSettings.FirstOrDefault()?.Name;
        if (engine is ITaxedSettings taxed)
        {
            taxed.TaxSetting = TaxSettings.FirstOrDefault()?.Name;
        }

        Engines.Add(engine);
        Apply(engine);
        return engine;
    }

    /// <summary>Adds an inflation setting with the defaults at the end of the list, named as <see cref="NextName"/> says.</summary>
    /// <returns>The setting added.</returns>
    public InflationSetting AddInflationSetting()
    {
        var setting = new InflationSetting { Name = NextName(SettingsPart.InflationSettings, Names.Inflation) };
        InflationSettings.Add(setting);
        return setting;
    }

    /// <summary>
    /// Adds a tax setting with the rules of the figures given at the end of the list, named after them as
    /// <see cref="NextName"/> says.
    /// </summary>
    /// <param name="choice">The figures.</param>
    /// <returns>The setting added.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no figures.</exception>
    public TaxSetting AddTaxSetting(TaxChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var setting = new TaxSetting { Name = NextName(SettingsPart.TaxSettings, Names.Tax(choice)) };
        TaxFigures.Pick(setting, choice);
        TaxSettings.Add(setting);
        return setting;
    }

    /// <summary>
    /// Copies an item of a list, under its name with the lowest free number (<see cref="NextName"/>), at the end of its list.
    /// A copy of an engine names the same settings.
    /// </summary>
    /// <param name="item">The item to copy.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="ArgumentException">The file holds no such item, or it's the shared settings.</exception>
    public SettingsItem Copy(SettingsItem item)
    {
        switch (Find(item))
        {
            case InflationSetting inflation:
                var inflationCopy = Copy(inflation);
                inflationCopy.Name = NextName(item.Part, inflation.Name);
                InflationSettings.Add(inflationCopy);
                return SettingsItem.Inflation(inflationCopy.Name);
            case TaxSetting tax:
                var taxCopy = Copy(tax);
                taxCopy.Name = NextName(item.Part, tax.Name);
                TaxSettings.Add(taxCopy);
                return SettingsItem.Tax(taxCopy.Name);
            case IEngineSettings engine:
                var engineCopy = CopyEngine(engine);
                engineCopy.Name = NextName(item.Part, engine.Name);
                Engines.Add(engineCopy);
                return SettingsItem.Engine(engineCopy);
            default:
                throw new ArgumentException($"The file holds no {item.Part} called \"{item.Name}\" to copy.", nameof(item));
        }
    }

    /// <summary>Renames an item of a list; renaming a setting follows into every engine that uses it.</summary>
    /// <param name="item">The item.</param>
    /// <param name="newName">The new name, without the spaces around it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="newName"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The file holds no such item, it's the shared settings, or the new name breaks a rule of <see cref="CheckName"/>.
    /// </exception>
    public void Rename(SettingsItem item, string newName)
    {
        ArgumentNullException.ThrowIfNull(newName);
        var found = Find(item) ?? throw new ArgumentException($"The file holds no {item.Part} called \"{item.Name}\" to rename.", nameof(item));
        var oldName = NameOf(found);
        if (CheckName(item.Part, newName, except: oldName) is [var issue, ..])
        {
            throw new ArgumentException($"The name can't be used: {issue.Kind}.", nameof(newName));
        }

        Renamed(found, oldName, newName.Trim());
    }

    /// <summary>
    /// Removes an item of a list. Engines that used a removed setting move to the first of its list, which they take
    /// (<see cref="Apply"/>).
    /// </summary>
    /// <param name="item">The item.</param>
    /// <exception cref="ArgumentException">The file holds no such item, or it's the shared settings.</exception>
    /// <exception cref="InvalidOperationException">It's the last of its list, or the last engine of its kind.</exception>
    public void Remove(SettingsItem item)
    {
        var found = Find(item) ?? throw new ArgumentException($"The file holds no {item.Part} called \"{item.Name}\" to remove.", nameof(item));
        switch (found)
        {
            case InflationSetting inflation:
                Last(InflationSettings.Count);
                InflationSettings.Remove(inflation);
                foreach (var engine in Engines.All.Where(engine => SettingsNames.Same(engine.InflationSetting, inflation.Name)))
                {
                    engine.InflationSetting = InflationSettings[0].Name;
                    Apply(engine);
                }

                break;
            case TaxSetting tax:
                Last(TaxSettings.Count);
                TaxSettings.Remove(tax);
                foreach (var engine in Engines.All.OfType<ITaxedSettings>().Where(engine => SettingsNames.Same(engine.TaxSetting, tax.Name)))
                {
                    engine.TaxSetting = TaxSettings[0].Name;
                    Apply(engine);
                }

                break;
            case IEngineSettings engine:
                Last(Engines.Of(engine.Engine).Count);
                Engines.Remove(engine);
                break;
        }

        static void Last(int count)
        {
            if (count <= 1)
            {
                throw new InvalidOperationException("The last item of a list can't be removed.");
            }
        }
    }

    /// <summary>
    /// The name to give a new item of a part: the name given when it's free, and otherwise that name, without a number below
    /// 1,000 it ends in (a year stays), with the lowest free number from 2 (<i>Mortgage 2</i>). Engines are numbered across
    /// every kind.
    /// </summary>
    /// <param name="part">The part the item goes into.</param>
    /// <param name="name">The name it would have.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The part is the shared settings.</exception>
    public string NextName(SettingsPart part, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return FreeName(name, NamesIn(part));
    }

    /// <summary>
    /// Checks a name for an item of a part: it's needed, at most <see cref="SettingsNames.MaximumLength"/> characters, not
    /// <see cref="SettingsNames.All"/>, and no other item of the list may have it (no other engine, for an engine).
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="name">The name.</param>
    /// <param name="except">The name of an item being renamed, which the new name may equal.</param>
    /// <returns>The problems, with the path <c>Name</c>; none for a good name.</returns>
    /// <exception cref="ArgumentException">The part is the shared settings.</exception>
    public IReadOnlyList<SettingsIssue> CheckName(SettingsPart part, string? name, string? except = null)
    {
        var taken = NamesIn(part);
        var issues = new List<SettingsIssue>();
        CheckNameRules(issues, nameof(SettingsItem.Name), name);
        if (!string.IsNullOrWhiteSpace(name) && taken.Exists(other => SettingsNames.Same(other, name)) && !SettingsNames.Same(name, except))
        {
            issues.Add(new SettingsIssue(nameof(SettingsItem.Name), IssueKind.Duplicate));
        }

        return issues;
    }

    /// <summary>
    /// Picks figures for a tax setting (<see cref="TaxFigures.Pick"/>). A name that follows the figures it had, as
    /// <see cref="SettingsNames.Tax"/> gives it (with a number or not), follows the new ones; a name of one's own stays.
    /// Engines that use it take its new rules (<see cref="Apply"/>).
    /// </summary>
    /// <param name="taxSetting">The tax setting's name.</param>
    /// <param name="choice">The figures.</param>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The file has no such tax setting, or the choice names no figures.</exception>
    public void PickFigures(string taxSetting, TaxChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var setting = FindTaxSetting(taxSetting)
            ?? throw new ArgumentException($"The file holds no tax setting called \"{taxSetting}\".", nameof(taxSetting));
        var standard = setting.BasedOn is null ? null : Names.Tax(setting.BasedOn);
        var follows = SettingsNames.Same(setting.Name, standard) || SettingsNames.Same(Stem(setting.Name.Trim()), standard);
        TaxFigures.Pick(setting, choice);
        if (follows)
        {
            var others = TaxSettings.Where(other => !ReferenceEquals(other, setting)).Select(other => other.Name).ToList();
            Renamed(setting, setting.Name, FreeName(Names.Tax(choice), others));
        }

        foreach (var engine in Engines.All.OfType<ITaxedSettings>().Where(engine => SettingsNames.Same(engine.TaxSetting, setting.Name)))
        {
            Apply(engine);
        }
    }

    /// <summary>
    /// Checks the file as a whole: the shared settings, the names of every item, every inflation and tax setting, and the
    /// settings each engine names. A taxed engine needs a tax setting the file has, and every engine an inflation setting;
    /// an untaxed engine may name none, or one the file doesn't have. The engines' own values are checked per run
    /// (<see cref="Resolve"/>, <see cref="IEngineSettings.Check"/>).
    /// </summary>
    /// <returns>The problems, each at its place in the file, such as <c>engines.mortgage[0].taxSetting</c>.</returns>
    public IReadOnlyList<SettingsIssue> Check()
    {
        var issues = new List<SettingsIssue>();
        if (General is not null)
        {
            issues.AddRange(General.Check().Select(issue => At(GeneralKey, issue)));
        }

        CheckList(issues, InflationSettingsKey, InflationSettings, setting => setting.Name, setting => setting.Check());
        CheckList(issues, TaxSettingsKey, TaxSettings, setting => setting.Name, setting => setting.Check());
        var engines = new List<string?>();
        foreach (var (kind, _, key) in Kinds)
        {
            var list = Engines.Of(kind);
            for (var index = 0; index < list.Count; index++)
            {
                var engine = list[index];
                var path = $"{EnginesKey}.{Checks.Item(key, index)}";
                CheckListName(issues, path, engine.Name, engines);
                CheckReference(issues, $"{path}.{InflationSettingKey}", engine.InflationSetting, FindInflationSetting(engine.InflationSetting) is not null);
                if (engine is ITaxedSettings taxed && engine.IsTaxed())
                {
                    CheckReference(issues, $"{path}.{TaxSettingKey}", taxed.TaxSetting, FindTaxSetting(taxed.TaxSetting) is not null);
                }
            }
        }

        return issues;
    }

    /// <summary>The place of an item in the file as it writes it, such as <c>engines.mortgage[1]</c> or <c>general</c>.</summary>
    /// <param name="item">The item.</param>
    /// <exception cref="ArgumentException">The file holds no such item.</exception>
    public string PathOf(SettingsItem item) => Find(item) switch
    {
        null when item.Part == SettingsPart.General && General is not null => GeneralKey,
        InflationSetting inflation => Checks.Item(InflationSettingsKey, InflationSettings.IndexOf(inflation)),
        TaxSetting tax => Checks.Item(TaxSettingsKey, TaxSettings.IndexOf(tax)),
        IEngineSettings engine => PathOf(engine),
        _ => throw new ArgumentException($"The file holds no {item.Part} called \"{item.Name}\".", nameof(item)),
    };

    /// <summary>
    /// Gives an engine the shared settings (the defaults when the file holds none) and the inflation and tax settings it
    /// names, as far as the file has them (<see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/>).
    /// </summary>
    /// <param name="engine">The engine; it gets copies.</param>
    /// <exception cref="ArgumentNullException"><paramref name="engine"/> is <see langword="null"/>.</exception>
    public void Apply(IEngineSettings engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        (General ?? new GeneralSettings()).ApplyTo(
            engine,
            FindInflationSetting(engine.InflationSetting),
            engine is ITaxedSettings taxed ? FindTaxSetting(taxed.TaxSetting) : null);
    }

    /// <summary>A copy of an engine that has taken its settings (<see cref="Apply"/>), to check or calculate.</summary>
    /// <param name="engine">The engine; it isn't changed.</param>
    /// <exception cref="ArgumentNullException"><paramref name="engine"/> is <see langword="null"/>.</exception>
    public IEngineSettings Resolve(IEngineSettings engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        var copy = CopyEngine(engine);
        Apply(copy);
        return copy;
    }

    /// <summary>
    /// Every combination of the engines, tax settings and inflation settings named: engine by engine, then tax setting by tax
    /// setting, then inflation setting by inflation setting. The count is always engines × tax settings × inflation
    /// settings: an engine that can't pay taxes runs once for every tax setting too. <see cref="SettingsNames.All"/> among
    /// the names stands for every one.
    /// </summary>
    /// <param name="engines">The engines' names; <see langword="null"/> for every engine.</param>
    /// <param name="taxSettings">The tax settings' names; <see langword="null"/> for each engine's own.</param>
    /// <param name="inflationSettings">The inflation settings' names; <see langword="null"/> for each engine's own.</param>
    /// <returns>The runs, each with a copy of its engine that has taken the run's settings.</returns>
    /// <exception cref="ArgumentException">A name isn't in the file.</exception>
    public IReadOnlyList<SettingsRun> Runs(
        IReadOnlyList<string>? engines = null,
        IReadOnlyList<string>? taxSettings = null,
        IReadOnlyList<string>? inflationSettings = null)
    {
        var chosenEngines = engines is null ? Engines.All : Picked(engines, Engines.All, engine => engine.Name, "engine", nameof(engines));
        var chosenTaxes = taxSettings is null ? null : Picked(taxSettings, TaxSettings, setting => setting.Name, "tax setting", nameof(taxSettings));
        var chosenInflations = inflationSettings is null
            ? null
            : Picked(inflationSettings, InflationSettings, setting => setting.Name, "inflation setting", nameof(inflationSettings));
        var general = General ?? new GeneralSettings();
        var runs = new List<SettingsRun>();
        foreach (var engine in chosenEngines)
        {
            var path = PathOf(engine);
            IReadOnlyList<TaxSetting?> taxes = chosenTaxes ?? [engine is ITaxedSettings taxed ? FindTaxSetting(taxed.TaxSetting) : null];
            IReadOnlyList<InflationSetting?> inflations = chosenInflations ?? [FindInflationSetting(engine.InflationSetting)];
            foreach (var tax in taxes)
            {
                foreach (var inflation in inflations)
                {
                    var copy = CopyEngine(engine);
                    if (chosenInflations is not null)
                    {
                        copy.InflationSetting = inflation!.Name;
                    }

                    if (chosenTaxes is not null && copy is ITaxedSettings taxedCopy)
                    {
                        taxedCopy.TaxSetting = tax!.Name;
                    }

                    general.ApplyTo(copy, inflation, tax);
                    runs.Add(new SettingsRun(engine.Name, path, copy, tax?.Name, inflation?.Name));
                }
            }
        }

        return runs;
    }

    /// <summary>The engine for a kind as a new visitor has it: its page's example.</summary>
    private static IEngineSettings NewEngine(EngineKind kind) => kind switch
    {
        EngineKind.CompoundInterest => new CompoundInterestSettings(),
        EngineKind.Mortgage => new MortgageSettings(),
        EngineKind.Pension => new PensionSettings(),
        EngineKind.Loan => new LoanSettings(),
        EngineKind.Plan => PlanSettings.Example(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind of engine is not a defined value."),
    };

    /// <summary>Copies of the engines a test picks, in their lists.</summary>
    private EngineLists Copied(Func<IEngineSettings, bool> keep) => new()
    {
        CompoundInterest = [.. Engines.CompoundInterest.Where(engine => keep(engine)).Select(engine => Copy(engine))],
        Mortgage = [.. Engines.Mortgage.Where(engine => keep(engine)).Select(engine => Copy(engine))],
        Pension = [.. Engines.Pension.Where(engine => keep(engine)).Select(engine => Copy(engine))],
        Loan = [.. Engines.Loan.Where(engine => keep(engine)).Select(engine => Copy(engine))],
        Plan = [.. Engines.Plan.Where(engine => keep(engine)).Select(engine => Copy(engine))],
    };

    /// <summary>The item a <see cref="SettingsItem"/> names: a setting or an engine; <see langword="null"/> when there's none.</summary>
    private object? Find(SettingsItem item) => item.Part switch
    {
        SettingsPart.InflationSettings => FindInflationSetting(item.Name),
        SettingsPart.TaxSettings => FindTaxSetting(item.Name),
        SettingsPart.General => null,
        _ => Engines.Find(item.Name) is { } engine && engine.Engine == SettingsParts.EngineOf(item.Part) ? engine : null,
    };

    /// <summary>The name of a setting or an engine.</summary>
    private static string NameOf(object item) => item switch
    {
        InflationSetting inflation => inflation.Name,
        TaxSetting tax => tax.Name,
        IEngineSettings engine => engine.Name,
        _ => throw new ArgumentException("Not an item of a list.", nameof(item)),
    };

    /// <summary>Gives an item a new name; a setting's new name follows into every engine that names it.</summary>
    private void Renamed(object item, string oldName, string newName)
    {
        switch (item)
        {
            case InflationSetting inflation:
                foreach (var engine in Engines.All.Where(engine => SettingsNames.Same(engine.InflationSetting, oldName)))
                {
                    engine.InflationSetting = newName;
                }

                inflation.Name = newName;
                break;
            case TaxSetting tax:
                foreach (var engine in Engines.All.OfType<ITaxedSettings>().Where(engine => SettingsNames.Same(engine.TaxSetting, oldName)))
                {
                    engine.TaxSetting = newName;
                }

                tax.Name = newName;
                break;
            case IEngineSettings engine:
                engine.Name = newName;
                break;
        }
    }

    /// <summary>The names the items of a part may not share: those of its list, or of every engine.</summary>
    private List<string> NamesIn(SettingsPart part) => part switch
    {
        SettingsPart.General => throw new ArgumentException("The shared settings have no name.", nameof(part)),
        SettingsPart.InflationSettings => [.. InflationSettings.Select(setting => setting.Name)],
        SettingsPart.TaxSettings => [.. TaxSettings.Select(setting => setting.Name)],
        _ => [.. Engines.All.Select(engine => engine.Name)],
    };

    /// <summary>The name given when no other has it, and otherwise its stem with the lowest free number, within the longest name.</summary>
    private static string FreeName(string name, List<string> taken)
    {
        bool Free(string candidate) => !taken.Exists(other => SettingsNames.Same(other, candidate));
        var trimmed = name.Trim();
        if (Free(trimmed))
        {
            return trimmed;
        }

        var stem = Stem(trimmed);
        for (var number = 2; ; number++)
        {
            var suffix = string.Create(CultureInfo.InvariantCulture, $" {number}");
            var room = SettingsNames.MaximumLength - suffix.Length;
            var candidate = (stem.Length > room ? stem[..room].TrimEnd() : stem) + suffix;
            if (Free(candidate))
            {
                return candidate;
            }
        }
    }

    /// <summary>A name without a number below 1,000 that it ends in, which a copy or a second item got: a year stays.</summary>
    private static string Stem(string name)
    {
        var space = name.LastIndexOf(' ');
        return space > 0
            && int.TryParse(name.AsSpan(space + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            && number < 1000
            && name[..space].TrimEnd() is { Length: > 0 } stem
                ? stem
                : name;
    }

    /// <summary>The rules every name keeps: needed, short enough, and not the command line's word for every one.</summary>
    private static void CheckNameRules(List<SettingsIssue> issues, string field, string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            issues.Add(new SettingsIssue(field, IssueKind.Required));
            return;
        }

        Checks.AtMost(issues, field, trimmed.Length, SettingsNames.MaximumLength);
        if (SettingsNames.Same(trimmed, SettingsNames.All))
        {
            issues.Add(new SettingsIssue(field, IssueKind.Reserved));
        }
    }

    /// <summary>The name of an item of a list, which no item before it may have.</summary>
    private static void CheckListName(List<SettingsIssue> issues, string path, string? name, List<string?> before)
    {
        var field = $"{path}.{NameKey}";
        CheckNameRules(issues, field, name);
        if (!string.IsNullOrWhiteSpace(name) && before.Exists(other => SettingsNames.Same(other, name)))
        {
            issues.Add(new SettingsIssue(field, IssueKind.Duplicate));
        }

        before.Add(name);
    }

    /// <summary>Every item of a list of settings: its name, then its own values, at its place.</summary>
    private static void CheckList<TSetting>(
        List<SettingsIssue> issues, string key, List<TSetting> list, Func<TSetting, string?> name, Func<TSetting, IReadOnlyList<SettingsIssue>> check)
    {
        var before = new List<string?>();
        for (var index = 0; index < list.Count; index++)
        {
            var path = Checks.Item(key, index);
            CheckListName(issues, path, name(list[index]), before);
            issues.AddRange(check(list[index]).Select(issue => At(path, issue)));
        }
    }

    /// <summary>A setting an engine needs: named, and one the file has.</summary>
    private static void CheckReference(List<SettingsIssue> issues, string field, string? name, bool found)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            issues.Add(new SettingsIssue(field, IssueKind.Required));
        }
        else if (!found)
        {
            issues.Add(new SettingsIssue(field, IssueKind.UnknownReference));
        }
    }

    /// <summary>An issue of an item at its place in the file, its path written as the JSON names it.</summary>
    private static SettingsIssue At(string path, SettingsIssue issue)
    {
        var field = string.Join('.', issue.Field.Split('.').Select(segment => JsonNamingPolicy.CamelCase.ConvertName(segment)));
        return issue with { Field = $"{path}.{field}" };
    }

    /// <summary>The place of an engine in the file.</summary>
    private string PathOf(IEngineSettings engine) =>
        $"{EnginesKey}.{Checks.Item(Kinds.Single(kind => kind.Kind == engine.Engine).Key, Engines.IndexOf(engine))}";

    /// <summary>The items a list of names picks, in the order named; <see cref="SettingsNames.All"/> picks every one.</summary>
    private static IReadOnlyList<TItem> Picked<TItem>(
        IReadOnlyList<string> names, IReadOnlyList<TItem> items, Func<TItem, string> nameOf, string what, string paramName)
    {
        if (names.Any(name => SettingsNames.Same(name, SettingsNames.All)))
        {
            return items;
        }

        return
        [
            .. names.Select(name => items.FirstOrDefault(item => SettingsNames.Same(nameOf(item), name))
                ?? throw new ArgumentException($"The file holds no {what} called \"{name}\".", paramName)),
        ];
    }

    /// <summary>An item of a list after an import: in place of the one with its name, or at the end.</summary>
    private static void Join<TSetting>(List<TSetting> list, TSetting item, string name)
        where TSetting : ISettings
    {
        var index = list.FindIndex(other => SettingsNames.Same(Named(other), name));
        if (index >= 0)
        {
            list[index] = item;
        }
        else
        {
            list.Add(item);
        }

        static string Named(TSetting setting) => setting switch
        {
            InflationSetting inflation => inflation.Name,
            TaxSetting tax => tax.Name,
            _ => "",
        };
    }

    /// <summary>
    /// An engine after an import: in place of the engine of its kind with its name, or at the end of its list. An engine of
    /// another kind with its name goes, as engines are named across every kind.
    /// </summary>
    private void Join(IEngineSettings engine)
    {
        var existing = Engines.Find(engine.Name);
        if (existing is not null && existing.Engine == engine.Engine)
        {
            Engines.Replace(Engines.IndexOf(existing), engine);
            return;
        }

        if (existing is not null)
        {
            Engines.Remove(existing);
        }

        Engines.Add(engine);
    }

    /// <summary>What importing an item would do, from the item as the file writes it, the one here and the example.</summary>
    private static ItemComparison Compared(SettingsItem item, JsonObject mine, JsonObject? theirs, JsonObject example)
    {
        var mineWritten = Write(mine, Compact);
        var theirsWritten = theirs is null ? null : Write(theirs, Compact);
        var exampleBare = Bare(example);
        return new ItemComparison(
            item,
            HoldsExample: Bare(mine) == exampleBare,
            SameAsHere: mineWritten == theirsWritten,
            ReplacesOwn: theirs is not null && Bare(theirs) != exampleBare && theirsWritten != mineWritten,
            IsNew: theirs is null);
    }

    /// <summary>An item as JSON without its name and the settings it names, to tell the example.</summary>
    private static string Bare(JsonObject node)
    {
        var bare = node.DeepClone().AsObject();
        foreach (var key in Naming)
        {
            bare.Remove(key);
        }

        return Write(bare, Compact);
    }

    /// <summary>The whole file as JSON nodes.</summary>
    private JsonObject ToNode()
    {
        var file = new JsonObject { [FormatKey] = Format, [VersionKey] = RunnerJson.CurrentVersion };
        if (ExportedOn is { } day)
        {
            file[ExportedOnKey] = day.ToString(DayFormat, CultureInfo.InvariantCulture);
        }

        if (General is not null)
        {
            file[GeneralKey] = Node(General);
        }

        if (InflationSettings.Count > 0)
        {
            file[InflationSettingsKey] = new JsonArray([.. InflationSettings.Select(setting => (JsonNode)Node(setting))]);
        }

        if (TaxSettings.Count > 0)
        {
            file[TaxSettingsKey] = new JsonArray([.. TaxSettings.Select(setting => (JsonNode)Node(setting))]);
        }

        var engines = new JsonObject();
        foreach (var (kind, _, key) in Kinds)
        {
            if (Engines.Of(kind) is { Count: > 0 } list)
            {
                engines[key] = new JsonArray([.. list.Select(engine => (JsonNode)EngineNode(engine))]);
            }
        }

        if (engines.Count > 0)
        {
            file[EnginesKey] = engines;
        }

        return file;
    }

    /// <summary>An engine without what it takes from its settings.</summary>
    private static JsonObject EngineNode(IEngineSettings engine)
    {
        var node = engine switch
        {
            CompoundInterestSettings pot => Node(pot),
            MortgageSettings mortgage => Node(mortgage),
            PensionSettings pension => Node(pension),
            LoanSettings loan => Node(loan),
            PlanSettings plan => Node(plan),
            _ => throw new ArgumentException("Not the settings of an engine this program has.", nameof(engine)),
        };
        foreach (var name in Applied)
        {
            node.Remove(name);
        }

        return node;
    }

    /// <summary>A file of version 2: the shared settings, the lists of settings and the engines, item by item.</summary>
    private static SettingsFile ReadVersion2(JsonObject file, SettingsNames names, List<ItemProblem> problems)
    {
        var read = new SettingsFile { Names = names, ExportedOn = DayOf(file[ExportedOnKey]) };
        if (file.TryGetPropertyValue(GeneralKey, out var generalNode))
        {
            if (generalNode is not JsonObject general)
            {
                problems.Add(new ItemProblem(SettingsPart.General, null, null, ImportProblem.Damaged));
            }
            else
            {
                var (settings, problem) = ReadItem(general, Deserialize<GeneralSettings>, settings => settings.Check());
                if (problem is { } found)
                {
                    problems.Add(new ItemProblem(SettingsPart.General, null, null, found));
                }
                else
                {
                    read.General = settings;
                }
            }
        }

        read.InflationSettings = ReadList(file, InflationSettingsKey, SettingsPart.InflationSettings, problems, Deserialize<InflationSetting>, (_, setting) => setting.Check());
        read.TaxSettings = ReadList(file, TaxSettingsKey, SettingsPart.TaxSettings, problems, Deserialize<TaxSetting>, WholeTaxSetting);
        if (!file.TryGetPropertyValue(EnginesKey, out var enginesNode))
        {
            return read;
        }

        if (enginesNode is not JsonObject engines)
        {
            problems.AddRange(Kinds.Select(kind => new ItemProblem(kind.Part, null, null, ImportProblem.Damaged)));
            return read;
        }

        read.Engines = new EngineLists
        {
            CompoundInterest = ReadList(engines, "compoundInterest", SettingsPart.CompoundInterest, problems, EngineReader<CompoundInterestSettings>(EngineKind.CompoundInterest), (_, engine) => engine.Check()),
            Mortgage = ReadList(engines, "mortgage", SettingsPart.Mortgage, problems, EngineReader<MortgageSettings>(EngineKind.Mortgage), (_, engine) => engine.Check()),
            Pension = ReadList(engines, "pension", SettingsPart.Pension, problems, EngineReader<PensionSettings>(EngineKind.Pension), (_, engine) => engine.Check()),
            Loan = ReadList(engines, "loan", SettingsPart.Loan, problems, EngineReader<LoanSettings>(EngineKind.Loan), (_, engine) => engine.Check()),
            Plan = ReadList(engines, "plan", SettingsPart.Plan, problems, EngineReader<PlanSettings>(EngineKind.Plan), (_, engine) => engine.Check()),
        };
        return read;
    }

    /// <summary>
    /// A list of items, each read on its own: an item that isn't an object, has no name, has a later version or doesn't read
    /// is a problem at its place, and a list that isn't a list is one problem.
    /// </summary>
    /// <param name="parent">The object the list is in.</param>
    /// <param name="key">The list's name in it.</param>
    /// <param name="part">The part the items belong to.</param>
    /// <param name="problems">Where the problems go.</param>
    /// <param name="deserialize">Reads an item.</param>
    /// <param name="walk">
    /// Checks what was read, so every value is walked once; it throws when the item doesn't hold what it should, and may
    /// complete the item from its JSON.
    /// </param>
    private static List<TItem> ReadList<TItem>(
        JsonObject parent,
        string key,
        SettingsPart part,
        List<ItemProblem> problems,
        Func<JsonObject, TItem> deserialize,
        Func<JsonObject, TItem, object> walk)
    {
        var items = new List<TItem>();
        if (!parent.TryGetPropertyValue(key, out var node))
        {
            return items;
        }

        if (node is not JsonArray list)
        {
            problems.Add(new ItemProblem(part, null, null, ImportProblem.Damaged));
            return items;
        }

        for (var index = 0; index < list.Count; index++)
        {
            if (list[index] is not JsonObject item || item[NameKey] is not JsonValue value || !value.TryGetValue<string>(out var name))
            {
                problems.Add(new ItemProblem(part, null, index, ImportProblem.Damaged));
                continue;
            }

            var (read, problem) = ReadItem(item, deserialize, read => walk(item, read));
            if (problem is { } found)
            {
                problems.Add(new ItemProblem(part, name, index, found));
            }
            else
            {
                items.Add(read!);
            }
        }

        return items;
    }

    /// <summary>An item read on its own: what it holds, or why it can't be imported.</summary>
    private static (TItem? Item, ImportProblem? Problem) ReadItem<TItem>(JsonObject node, Func<JsonObject, TItem> deserialize, Func<TItem, object> walk)
    {
        if (VersionProblem(node) is { } problem)
        {
            return (default, problem);
        }

        try
        {
            var item = deserialize(node);

            // Checks walk every value: when they can't, a page couldn't either.
            _ = walk(item);
            return (item, null);
        }
        catch (Exception exception) when (IsDamage(exception))
        {
            return (default, ImportProblem.Damaged);
        }
    }

    /// <summary>Reads an engine of a kind, which damages it when it says it's another kind.</summary>
    private static Func<JsonObject, TSettings> EngineReader<TSettings>(EngineKind kind)
        where TSettings : class, IEngineSettings =>
        node => node.TryGetPropertyValue(EngineKey, out var named) && !IsText(named, kind.ToString())
            ? throw new JsonException($"The item holds the settings of another engine than a {kind}.")
            : Deserialize<TSettings>(node);

    /// <summary>
    /// A tax setting with its rules: written out, or left out when they follow figures the program has, which it then gets;
    /// otherwise it doesn't hold what it should.
    /// </summary>
    private static object WholeTaxSetting(JsonObject node, TaxSetting setting)
    {
        if (!node.ContainsKey(RulesKey))
        {
            setting.Rules = !setting.Changed && Figures(setting.BasedOn) is { } rules
                ? rules
                : throw new JsonException("The tax setting's rules are left out, and its figures can't rebuild them.");
        }

        return setting.Check();
    }

    /// <summary>
    /// A file of version 1: the Settings page (the shared settings and the presets of one's own) becomes the shared settings,
    /// one inflation setting and the tax settings, and each page one engine named after its page, using those settings.
    /// </summary>
    private static SettingsFile ReadVersion1(JsonObject file, SettingsNames names, List<ItemProblem> problems)
    {
        var read = new SettingsFile { Names = names, ExportedOn = DayOf(file[ExportedOnKey]), FromVersion1 = true };
        var (inflation, tax, currency) = ReadVersion1SettingsPage(file, read, problems);
        if (file[Version1PagesKey] is not JsonObject pages)
        {
            return read;
        }

        foreach (var (kind, part, key) in Kinds)
        {
            if (!pages.TryGetPropertyValue(key, out var node))
            {
                continue;
            }

            ImportProblem? problem = ImportProblem.Damaged;
            var engine = node is JsonObject page ? ReadVersion1Page(kind, page, out problem) : null;
            if (engine is null)
            {
                problems.Add(new ItemProblem(part, null, null, problem ?? ImportProblem.Damaged));
                continue;
            }

            engine.Version = RunnerJson.CurrentVersion;
            engine.Name = names.Engine(kind);
            engine.Currency = currency ?? engine.Currency;
            engine.InflationSetting = inflation;
            if (engine is ITaxedSettings taxed)
            {
                taxed.TaxSetting = tax;
            }

            read.Engines.Add(engine);
        }

        return read;
    }

    /// <summary>A page of version 1 as an engine; <see langword="null"/>, with why, when it can't be imported.</summary>
    private static IEngineSettings? ReadVersion1Page(EngineKind kind, JsonObject page, out ImportProblem? problem)
    {
        Func<JsonObject, IEngineSettings> reader = kind switch
        {
            EngineKind.CompoundInterest => EngineReader<CompoundInterestSettings>(kind),
            EngineKind.Mortgage => EngineReader<MortgageSettings>(kind),
            EngineKind.Pension => EngineReader<PensionSettings>(kind),
            EngineKind.Loan => EngineReader<LoanSettings>(kind),
            _ => EngineReader<PlanSettings>(kind),
        };
        (var engine, problem) = ReadItem(page, reader, read => read.Check());
        return engine;
    }

    /// <summary>
    /// The Settings page of version 1, as the shared settings, one inflation setting and the tax settings; a damaged page
    /// damages all three. Gives the names the engines use and the currency every amount was in.
    /// </summary>
    private static (string? Inflation, string? Tax, Currency? Currency) ReadVersion1SettingsPage(
        JsonObject file, SettingsFile read, List<ItemProblem> problems)
    {
        var hasGeneral = file.TryGetPropertyValue(GeneralKey, out var generalNode);
        var hasPresets = file.TryGetPropertyValue(Version1PresetsKey, out var presetsNode);
        if (!hasGeneral && !hasPresets)
        {
            return (null, null, null);
        }

        var general = generalNode as JsonObject;
        var presetsObject = presetsNode as JsonObject;
        var problem = general is null || (hasPresets && presetsObject is null)
            ? ImportProblem.Damaged
            : VersionProblem(general) ?? (presetsObject is null ? null : VersionProblem(presetsObject));
        Version1General? shared = null;
        var presets = new Version1Presets();
        if (problem is null)
        {
            try
            {
                presets = presetsObject is null ? new Version1Presets() : Deserialize<Version1Presets>(presetsObject);
                shared = Deserialize<Version1General>(general!);
                if (!UsableNames(presets) || !WholeRules(general!, shared, presets))
                {
                    problem = ImportProblem.Damaged;
                }
                else
                {
                    // Checks walk every value: when they can't, a page couldn't either.
                    _ = shared.Inflation.Check(nameof(Version1General.Inflation));
                    _ = shared.Scenarios.Check(nameof(Version1General.Scenarios));
                    _ = shared.History.Check(nameof(Version1General.History));
                    _ = TaxRulesChecks.Check(shared.TaxRules!, nameof(Version1General.TaxRules));
                    foreach (var preset in presets.Presets)
                    {
                        _ = TaxRulesChecks.Check(preset.Rules, nameof(Version1Preset.Rules));
                    }
                }
            }
            catch (Exception exception) when (IsDamage(exception))
            {
                problem = ImportProblem.Damaged;
            }
        }

        if (problem is { } found || shared is null)
        {
            var why = problem ?? ImportProblem.Damaged;
            problems.Add(new ItemProblem(SettingsPart.General, null, null, why));
            problems.Add(new ItemProblem(SettingsPart.InflationSettings, null, null, why));
            problems.Add(new ItemProblem(SettingsPart.TaxSettings, null, null, why));
            return (null, null, null);
        }

        read.General = new GeneralSettings
        {
            StartYear = shared.StartYear,
            IncludeRandomRuns = shared.Scenarios.IncludeRandomRuns,
            Runs = shared.Scenarios.Runs,
            Seed = shared.Scenarios.Seed,
            PlanRuns = shared.PlanRuns,
            History = shared.History,
        };
        read.InflationSettings.Add(new InflationSetting
        {
            Name = read.Names.Inflation,
            Inflation = shared.Inflation,
            Movement = shared.Scenarios.Movement,
            Correlation = shared.Scenarios.Correlation,
            Persistence = shared.Scenarios.Persistence,
        });
        var fromPresets = presets.Presets.Select(preset => Followed(new TaxSetting
        {
            Name = preset.Name.Trim(),
            BasedOn = preset.BasedOn?.ToChoice() ?? TaxChoice.Blank(),
            Changed = true,
            Rules = preset.Rules,
        })).ToList();
        var choice = shared.TaxChoice;
        var own = choice.Kind == Version1TaxChoiceKind.Own ? fromPresets.Find(preset => SettingsNames.Same(preset.Name, choice.Name)) : null;
        string tax;
        if (own is not null && !shared.TaxRulesChanged)
        {
            tax = own.Name;
            read.TaxSettings.AddRange(fromPresets);
        }
        else
        {
            var basedOn = choice.Kind == Version1TaxChoiceKind.Own ? own?.BasedOn ?? TaxChoice.Blank() : choice.ToChoice();
            var standard = choice.Kind == Version1TaxChoiceKind.Own ? choice.Name!.Trim() : read.Names.Tax(basedOn);
            var inUse = new TaxSetting
            {
                Name = FreeName(standard, [.. fromPresets.Select(preset => preset.Name)]),
                BasedOn = basedOn,
                Changed = shared.TaxRulesChanged || choice.Kind == Version1TaxChoiceKind.Own,
                Rules = shared.TaxRules!,
            };
            tax = Followed(inUse).Name;
            read.TaxSettings.Add(inUse);
            read.TaxSettings.AddRange(fromPresets);
        }

        return (read.Names.Inflation, tax, shared.Currency);
    }

    /// <summary>A tax setting whose rules are its figures' counts as unchanged, and one whose rules differ as changed.</summary>
    private static TaxSetting Followed(TaxSetting setting)
    {
        setting.Changed = !TaxFigures.FollowsFigures(setting);
        return setting;
    }

    /// <summary>
    /// Whether the shared settings of version 1 have their tax rules: written out, or named by where they came from when
    /// they weren't changed and the program or the file's presets can rebuild them, which they then get.
    /// </summary>
    private static bool WholeRules(JsonObject node, Version1General settings, Version1Presets presets)
    {
        if (node.ContainsKey(Version1TaxRulesKey))
        {
            return settings.TaxRules is not null;
        }

        if (settings.TaxRulesChanged)
        {
            return false;
        }

        settings.TaxRules = settings.TaxChoice.Kind == Version1TaxChoiceKind.Own
            ? presets.Presets.Find(preset => SettingsNames.Same(preset.Name, settings.TaxChoice.Name))?.Rules.Copy()
            : Figures(settings.TaxChoice.ToChoice());
        return settings.TaxRules is not null;
    }

    /// <summary>Whether every preset of version 1 has a name a tax setting can have: given, short enough, and given once.</summary>
    private static bool UsableNames(Version1Presets presets)
    {
        var names = new List<string>();
        foreach (var preset in presets.Presets)
        {
            var issues = new List<SettingsIssue>();
            CheckNameRules(issues, NameKey, preset?.Name);
            if (preset is null || issues.Count > 0 || names.Exists(name => SettingsNames.Same(name, preset.Name)))
            {
                return false;
            }

            names.Add(preset.Name);
        }

        return true;
    }

    /// <summary>The rules of figures; <see langword="null"/> when they name none.</summary>
    private static TaxSystemData? Figures(TaxChoice? choice)
    {
        if (choice is null)
        {
            return null;
        }

        try
        {
            return TaxFigures.RulesOf(choice);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The version a file or an item says; 2 when it says none.</summary>
    private static int VersionOf(JsonObject node) =>
        node[VersionKey] is JsonValue value && value.TryGetValue<int>(out var number) ? number : RunnerJson.CurrentVersion;

    /// <summary>What a version says: nothing when it's one this program reads, or none is given.</summary>
    private static ImportProblem? VersionProblem(JsonObject node)
    {
        if (!node.TryGetPropertyValue(VersionKey, out var version))
        {
            return null;
        }

        if (version is not JsonValue value || !value.TryGetValue<int>(out var number))
        {
            return ImportProblem.Damaged;
        }

        return number > RunnerJson.CurrentVersion ? ImportProblem.LaterVersion : null;
    }

    /// <summary>The errors that mean an item doesn't hold what it should, as a file from outside may not.</summary>
    private static bool IsDamage(Exception exception) =>
        exception is JsonException or NotSupportedException or InvalidOperationException or ArgumentException or FormatException
            or NullReferenceException or IndexOutOfRangeException or KeyNotFoundException or InvalidCastException
            or ArithmeticException;

    /// <summary>Whether a node is the given text.</summary>
    private static bool IsText(JsonNode? node, string text) =>
        node is JsonValue value && value.TryGetValue<string>(out var actual) && actual == text;

    /// <summary>The day a node names, if it names one the way the file writes it.</summary>
    private static DateOnly? DayOf(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text)
            && DateOnly.TryParseExact(text, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
                ? day
                : null;

    /// <summary>Settings from a node, read strictly.</summary>
    private static TSettings Deserialize<TSettings>(JsonNode node)
        where TSettings : class =>
        node.Deserialize((JsonTypeInfo<TSettings>)Strict.GetTypeInfo(typeof(TSettings)))
            ?? throw new JsonException("The item holds no settings.");

    /// <summary>Settings as JSON nodes, as <see cref="RunnerJson"/> writes them.</summary>
    private static JsonObject Node<TSettings>(TSettings settings)
        where TSettings : class, ISettings =>
        JsonNode.Parse(RunnerJson.Serialize(settings))!.AsObject();

    /// <summary>A copy of settings of their own, through their JSON.</summary>
    [return: NotNullIfNotNull(nameof(settings))]
    private static TSettings? Copy<TSettings>(TSettings? settings)
        where TSettings : class, ISettings =>
        settings is null ? null : RunnerJson.Deserialize<TSettings>(RunnerJson.Serialize(settings));

    /// <summary>A copy of an engine of its own, whatever its kind.</summary>
    private static IEngineSettings CopyEngine(IEngineSettings engine) => engine switch
    {
        CompoundInterestSettings pot => Copy(pot),
        MortgageSettings mortgage => Copy(mortgage),
        PensionSettings pension => Copy(pension),
        LoanSettings loan => Copy(loan),
        PlanSettings plan => Copy(plan),
        _ => throw new ArgumentException("Not the settings of an engine this program has.", nameof(engine)),
    };

    /// <summary>JSON nodes as text.</summary>
    private static string Write(JsonNode node, JsonWriterOptions options)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, options))
        {
            node.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
