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
using InterestEngine.Data.TaxSystems;

namespace InterestEngine.Runner;

/// <summary>
/// Everything a visitor set on the site, to keep or to take to another device: the Settings page (the shared settings and
/// the presets of one's own) and the settings of every page, as a file (<see cref="ToJson"/>) or as what a link carries
/// (<see cref="ToLinkData"/>). Every part is optional: a file holds the parts chosen when it was exported
/// (<see cref="Only(IEnumerable{SettingsItem})"/>).
/// </summary>
/// <remarks>
/// <para>
/// Results aren't in it: a page calculates them again. The random futures take the same seed, so they usually come out the
/// same, unless the site changed in between.
/// </para>
/// <para>
/// Everything is written once. A page leaves out what it takes from the Settings page (what
/// <see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/> copies in), and tax rules that weren't changed are named by where they came from
/// when the site can rebuild them from that, as it does on every start (<see cref="TaxPresetCatalog.Refresh"/>). The file
/// carries a marker (<see cref="Format"/>) and the version of its format (<see cref="RunnerJson.CurrentVersion"/>), and
/// every part is read on its own (<see cref="Read"/>), so a damaged part, or one written by a later version of the site,
/// doesn't keep the others from being imported.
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
    private const string TaxPresetsKey = "taxPresets";
    private const string PagesKey = "pages";
    private const string EngineKey = "engine";
    private const string TaxRulesKey = "taxRules";
    private const string DayFormat = "yyyy-MM-dd";

    /// <summary>The pages, by the name the file writes them under, in the order of the parts.</summary>
    private static readonly (SettingsPart Part, string Key, EngineKind Engine)[] Pages =
    [
        (SettingsPart.CompoundInterest, "compoundInterest", EngineKind.CompoundInterest),
        (SettingsPart.Mortgage, "mortgage", EngineKind.Mortgage),
        (SettingsPart.Pension, "pension", EngineKind.Pension),
        (SettingsPart.Loan, "loan", EngineKind.Loan),
        (SettingsPart.Plan, "plan", EngineKind.Plan),
    ];

    /// <summary>What a page leaves out, by the names the JSON gives them: what it takes from the Settings page.</summary>
    private static readonly string[] Applied =
        [.. GeneralSettings.AppliedProperties.Select(JsonNamingPolicy.CamelCase.ConvertName)];

    /// <summary>A file may have been edited by hand, so it may hold comments and trailing commas.</summary>
    private static readonly JsonDocumentOptions HandWritten = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>
    /// A file is read more strictly than what the browser remembers: nothing (<c>null</c>) where a value is needed makes its
    /// part damaged, instead of a page that breaks later. An item's kind may stand anywhere in it, as a hand might put it.
    /// </summary>
    private static readonly JsonSerializerOptions Strict = new(RunnerJsonContext.Default.Options)
    {
        RespectNullableAnnotations = true,
        AllowOutOfOrderMetadataProperties = true,
    };

    /// <summary>A file is meant to be read: indented, and letters such as the é in a preset's name stay as they are.</summary>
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

    /// <summary>
    /// The shared settings of the Settings page; <see langword="null"/> when the file doesn't hold that part. Together with
    /// <see cref="TaxPresets"/> they make the part <see cref="SettingsPart.SettingsPage"/>.
    /// </summary>
    public GeneralSettings? General { get; set; }

    /// <summary>
    /// The presets of one's own, which belong to the Settings page; only read and written with <see cref="General"/>, and
    /// <see langword="null"/> there means none.
    /// </summary>
    public OwnTaxPresets? TaxPresets { get; set; }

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
    public IReadOnlyList<SettingsItem> Items => throw new NotImplementedException();

    /// <summary>The compound interest page's settings; <see langword="null"/> when the file doesn't hold them.</summary>
    public CompoundInterestSettings? CompoundInterest { get; set; }

    /// <summary>The mortgage page's settings; <see langword="null"/> when the file doesn't hold them.</summary>
    public MortgageSettings? Mortgage { get; set; }

    /// <summary>The pension page's settings; <see langword="null"/> when the file doesn't hold them.</summary>
    public PensionSettings? Pension { get; set; }

    /// <summary>The loan page's settings; <see langword="null"/> when the file doesn't hold them.</summary>
    public LoanSettings? Loan { get; set; }

    /// <summary>The plan page's settings; <see langword="null"/> when the file doesn't hold them.</summary>
    public PlanSettings? Plan { get; set; }

    /// <summary>
    /// The parts it holds, in the order of <see cref="SettingsPart"/>. The Settings page counts when <see cref="General"/>
    /// is set.
    /// </summary>
    public IReadOnlyList<SettingsPart> Parts
    {
        get
        {
            var parts = new List<SettingsPart>();
            if (General is not null)
            {
                parts.Add(SettingsPart.SettingsPage);
            }

            parts.AddRange(Pages.Where(page => PageOf(page.Part) is not null).Select(page => page.Part));
            return parts;
        }
    }

    /// <summary>
    /// What a new visitor has: the default shared settings, one inflation setting and one tax setting with their defaults,
    /// and one engine of every kind, each its page's example, named after its page and using those two settings.
    /// </summary>
    /// <param name="names">The names to give them; English unless given.</param>
    public static SettingsFile Examples(SettingsNames? names = null) => new()
    {
        General = new GeneralSettings(),
        TaxPresets = new OwnTaxPresets(),
        CompoundInterest = new CompoundInterestSettings(),
        Mortgage = new MortgageSettings(),
        Pension = new PensionSettings(),
        Loan = new LoanSettings(),
        Plan = PlanSettings.Example(),
    };

    /// <summary>
    /// A copy with only the chosen items, of those it holds, and the inflation and tax settings the chosen engines use, so the
    /// copy runs on its own: what an export writes.
    /// </summary>
    /// <param name="items">The items to keep.</param>
    /// <returns>A file of settings of its own, so changing one leaves the other as it is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    public SettingsFile Only(IEnumerable<SettingsItem> items) => throw new NotImplementedException();

    /// <summary>A copy with only the chosen parts, of those it holds: what an export writes.</summary>
    /// <param name="parts">The parts to keep.</param>
    /// <returns>A file of settings of its own, so changing one leaves the other as it is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parts"/> is <see langword="null"/>.</exception>
    public SettingsFile Only(IEnumerable<SettingsPart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var chosen = parts.ToHashSet();
        var settingsPage = chosen.Contains(SettingsPart.SettingsPage) && General is not null;
        return new SettingsFile
        {
            ExportedOn = ExportedOn,
            General = settingsPage ? Copy(General) : null,
            TaxPresets = settingsPage ? Copy(TaxPresets) : null,
            CompoundInterest = chosen.Contains(SettingsPart.CompoundInterest) ? Copy(CompoundInterest) : null,
            Mortgage = chosen.Contains(SettingsPart.Mortgage) ? Copy(Mortgage) : null,
            Pension = chosen.Contains(SettingsPart.Pension) ? Copy(Pension) : null,
            Loan = chosen.Contains(SettingsPart.Loan) ? Copy(Loan) : null,
            Plan = chosen.Contains(SettingsPart.Plan) ? Copy(Plan) : null,
        };
    }

    /// <summary>
    /// The file: JSON, indented so it can be read and compared, with the marker, the version and the parts it holds. A page
    /// leaves out what it takes from the Settings page, and unchanged tax rules the site can rebuild are named, not written
    /// out.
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
    /// Reads a file written by <see cref="ToJson"/>, part by part. A part that can't be read is reported with why, and the
    /// others can still be imported. A setting the file doesn't hold keeps its default, and a part this site doesn't know is
    /// passed over. Nothing is imported yet.
    /// </summary>
    /// <param name="json">The file's contents.</param>
    /// <returns>
    /// What could be read: the whole file has a problem (<see cref="SettingsImport.Problem"/>) when it is too large, isn't a
    /// settings file of this site, or was written by a later version.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    /// <param name="names">The names the file gives what it makes, also when it converts a file of version 1.</param>
    public static SettingsImport Read(string json, SettingsNames? names = null)
    {
        ArgumentNullException.ThrowIfNull(json);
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

            var problems = new Dictionary<SettingsPart, ImportProblem>();
            var read = new SettingsFile { ExportedOn = DayOf(file[ExportedOnKey]) };
            ReadSettingsPage(file, read, problems);
            if (file[PagesKey] is JsonObject pages)
            {
                read.CompoundInterest = ReadPage<CompoundInterestSettings>(pages, SettingsPart.CompoundInterest, problems);
                read.Mortgage = ReadPage<MortgageSettings>(pages, SettingsPart.Mortgage, problems);
                read.Pension = ReadPage<PensionSettings>(pages, SettingsPart.Pension, problems);
                read.Loan = ReadPage<LoanSettings>(pages, SettingsPart.Loan, problems);
                read.Plan = ReadPage<PlanSettings>(pages, SettingsPart.Plan, problems);
            }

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
    /// <exception cref="ArgumentNullException"><paramref name="data"/> is <see langword="null"/>.</exception>
    /// <param name="names">The names the file gives what it makes, also when it converts a file of version 1.</param>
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

            return Read(StrictUtf8.GetString(unpacked.GetBuffer(), 0, (int)unpacked.Length));
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or DecoderFallbackException)
        {
            return new SettingsImport(ImportProblem.NotSettings);
        }
    }

    /// <summary>
    /// For each part this file holds, what importing it would do to <paramref name="here"/>, in the order of
    /// <see cref="Parts"/>.
    /// </summary>
    /// <param name="here">What this device has: every part, with the example where a page holds nothing.</param>
    /// <exception cref="ArgumentNullException"><paramref name="here"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<PartComparison> ComparePartsWith(SettingsFile here)
    {
        ArgumentNullException.ThrowIfNull(here);
        var examples = Examples();
        var comparisons = new List<PartComparison>();
        foreach (var part in Parts)
        {
            var mine = Written(part);
            var theirs = here.Written(part);
            var example = examples.Written(part);
            var (added, replaced) = part == SettingsPart.SettingsPage ? Joined(TaxPresets, here.TaxPresets) : ([], []);
            var noPresets = part != SettingsPart.SettingsPage || TaxPresets is not { Presets.Count: > 0 };
            comparisons.Add(new PartComparison(
                part,
                HoldsExample: mine == example && noPresets,
                SameAsHere: mine == theirs && added.Count == 0 && replaced.Count == 0,
                ReplacesOwn: theirs is not null && theirs != example && theirs != mine,
                AddedPresets: added,
                ReplacedPresets: replaced));
        }

        return comparisons;
    }

    /// <summary>
    /// What this device has after importing the chosen parts of this file. The Settings page replaces the shared settings
    /// here and adds its presets of one's own to those here, replacing one with the same name; rules from a preset of one's
    /// own that this file doesn't hold count as changed; then rules that weren't changed follow their preset
    /// (<see cref="TaxPresetCatalog.Refresh"/>). Each chosen page replaces the page here and takes the shared settings it
    /// then has (<see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/>). A part not chosen, or not in this file, stays as it is.
    /// </summary>
    /// <param name="here">What this device has; it isn't changed.</param>
    /// <param name="parts">The parts to import.</param>
    /// <returns>A new file of settings of its own: nothing in it is shared with this file or with <paramref name="here"/>.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public SettingsFile ImportInto(SettingsFile here, IEnumerable<SettingsPart> parts)
    {
        ArgumentNullException.ThrowIfNull(here);
        ArgumentNullException.ThrowIfNull(parts);
        var held = Parts;
        var chosen = parts.Where(held.Contains).ToHashSet();
        var result = here.Only(Enum.GetValues<SettingsPart>());
        result.TaxPresets = Copy(here.TaxPresets);

        if (chosen.Contains(SettingsPart.SettingsPage))
        {
            var presets = result.TaxPresets ?? new OwnTaxPresets();
            var incoming = Copy(TaxPresets) ?? new OwnTaxPresets();
            foreach (var preset in incoming.Presets)
            {
                var index = presets.Presets.FindIndex(other => TaxPresetCatalog.SameName(other.Name, preset.Name));
                if (index >= 0)
                {
                    presets.Presets[index] = preset;
                }
                else
                {
                    presets.Presets.Add(preset);
                }
            }

            var general = Copy(General)!;
            if (general.TaxChoice is { Kind: TaxChoiceKind.Own } own
                && !incoming.Presets.Exists(preset => TaxPresetCatalog.SameName(preset.Name, own.Name)))
            {
                // A preset here with that name isn't the one the rules came from, so it mustn't take their place.
                general.TaxRulesChanged = true;
            }

            new TaxPresetCatalog(presets).Refresh(general);
            result.General = general;
            result.TaxPresets = presets;
        }

        result.CompoundInterest = Imported(chosen, SettingsPart.CompoundInterest, CompoundInterest, result.CompoundInterest, result.General);
        result.Mortgage = Imported(chosen, SettingsPart.Mortgage, Mortgage, result.Mortgage, result.General);
        result.Pension = Imported(chosen, SettingsPart.Pension, Pension, result.Pension, result.General);
        result.Loan = Imported(chosen, SettingsPart.Loan, Loan, result.Loan, result.General);
        result.Plan = Imported(chosen, SettingsPart.Plan, Plan, result.Plan, result.General);
        return result;
    }


    /// <summary>
    /// For each item this file holds, what importing it would do to <paramref name="here"/>, in the order of
    /// <see cref="Items"/>. An item of a list meets the one here with the same name (<see cref="SettingsNames.Same"/>).
    /// </summary>
    /// <param name="here">What this device has.</param>
    /// <exception cref="ArgumentNullException"><paramref name="here"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<ItemComparison> CompareWith(SettingsFile here) => throw new NotImplementedException();

    /// <summary>
    /// What this device has after importing the chosen items of this file. The shared settings replace those here. An item
    /// of a list replaces the one here with the same name, where it is, or is added at the end of its list; a chosen engine
    /// brings the inflation and tax settings it uses. A tax setting whose rules differ from what its figures give now counts
    /// as changed, so it keeps the file's rules. Every engine imported then takes its settings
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
    public SettingsFile ImportInto(SettingsFile here, IEnumerable<SettingsItem> items) => throw new NotImplementedException();

    /// <summary>The inflation setting with a name (<see cref="SettingsNames.Same"/>); <see langword="null"/> when there's none.</summary>
    /// <param name="name">The name.</param>
    public InflationSetting? FindInflationSetting(string? name) => throw new NotImplementedException();

    /// <summary>The tax setting with a name (<see cref="SettingsNames.Same"/>); <see langword="null"/> when there's none.</summary>
    /// <param name="name">The name.</param>
    public TaxSetting? FindTaxSetting(string? name) => throw new NotImplementedException();

    /// <summary>
    /// Adds an engine of a kind at the end of its list: its page's example, named after its page with the lowest free number
    /// when that's taken (<see cref="NextName"/>), using the first inflation setting and, when it can pay taxes, the first tax
    /// setting, which it takes (<see cref="Apply"/>).
    /// </summary>
    /// <param name="kind">The kind of engine.</param>
    /// <returns>The engine added.</returns>
    public IEngineSettings AddEngine(EngineKind kind) => throw new NotImplementedException();

    /// <summary>Adds an inflation setting with the defaults at the end of the list, named as <see cref="NextName"/> says.</summary>
    /// <returns>The setting added.</returns>
    public InflationSetting AddInflationSetting() => throw new NotImplementedException();

    /// <summary>
    /// Adds a tax setting with the rules of the figures given at the end of the list, named after them as
    /// <see cref="NextName"/> says.
    /// </summary>
    /// <param name="choice">The figures.</param>
    /// <returns>The setting added.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The choice names no figures.</exception>
    public TaxSetting AddTaxSetting(TaxChoice choice) => throw new NotImplementedException();

    /// <summary>
    /// Copies an item of a list, under its name with the lowest free number (<see cref="NextName"/>), at the end of its list.
    /// A copy of an engine names the same settings.
    /// </summary>
    /// <param name="item">The item to copy.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="ArgumentException">The file holds no such item, or it's the shared settings.</exception>
    public SettingsItem Copy(SettingsItem item) => throw new NotImplementedException();

    /// <summary>Renames an item of a list; renaming a setting follows into every engine that uses it.</summary>
    /// <param name="item">The item.</param>
    /// <param name="newName">The new name, without the spaces around it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="newName"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The file holds no such item, it's the shared settings, or the new name breaks a rule of <see cref="CheckName"/>.
    /// </exception>
    public void Rename(SettingsItem item, string newName) => throw new NotImplementedException();

    /// <summary>
    /// Removes an item of a list. Engines that used a removed setting move to the first of its list, which they take
    /// (<see cref="Apply"/>).
    /// </summary>
    /// <param name="item">The item.</param>
    /// <exception cref="ArgumentException">The file holds no such item, or it's the shared settings.</exception>
    /// <exception cref="InvalidOperationException">It's the last of its list, or the last engine of its kind.</exception>
    public void Remove(SettingsItem item) => throw new NotImplementedException();

    /// <summary>
    /// The name to give a new item of a part: the name given when it's free, and otherwise that name, without a number it
    /// ends in, with the lowest free number from 2 (<i>Mortgage 2</i>). Engines are numbered across every kind.
    /// </summary>
    /// <param name="part">The part the item goes into.</param>
    /// <param name="name">The name it would have.</param>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The part is the shared settings.</exception>
    public string NextName(SettingsPart part, string name) => throw new NotImplementedException();

    /// <summary>
    /// Checks a name for an item of a part: it's needed, at most <see cref="SettingsNames.MaximumLength"/> characters, not
    /// <see cref="SettingsNames.All"/>, and no other item of the list may have it (no other engine, for an engine).
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="name">The name.</param>
    /// <param name="except">The name of an item being renamed, which the new name may equal.</param>
    /// <returns>The problems, with the path <c>Name</c>; none for a good name.</returns>
    public IReadOnlyList<SettingsIssue> CheckName(SettingsPart part, string? name, string? except = null) =>
        throw new NotImplementedException();

    /// <summary>
    /// Picks figures for a tax setting (<see cref="TaxFigures.Pick"/>). A name that follows the figures it had, as
    /// <see cref="SettingsNames.Tax"/> gives it (with a number or not), follows the new ones; a name of one's own stays.
    /// </summary>
    /// <param name="taxSetting">The tax setting's name.</param>
    /// <param name="choice">The figures.</param>
    /// <exception cref="ArgumentNullException"><paramref name="choice"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The file has no such tax setting, or the choice names no figures.</exception>
    public void PickFigures(string taxSetting, TaxChoice choice) => throw new NotImplementedException();

    /// <summary>
    /// Checks the file as a whole: the shared settings, the names of every item, every inflation and tax setting, and the
    /// settings each engine names. A taxed engine needs a tax setting the file has, and every engine an inflation setting;
    /// an untaxed engine may name none, or one the file doesn't have. The engines' own values are checked per run
    /// (<see cref="Resolve"/>, <see cref="IEngineSettings.Check"/>).
    /// </summary>
    /// <returns>The problems, each at its place in the file, such as <c>engines.mortgage[0].taxSetting</c>.</returns>
    public IReadOnlyList<SettingsIssue> Check() => throw new NotImplementedException();

    /// <summary>The place of an item in the file as it writes it, such as <c>engines.mortgage[1]</c> or <c>general</c>.</summary>
    /// <param name="item">The item.</param>
    /// <exception cref="ArgumentException">The file holds no such item.</exception>
    public string PathOf(SettingsItem item) => throw new NotImplementedException();

    /// <summary>
    /// Gives an engine the shared settings (the defaults when the file holds none) and the inflation and tax settings it
    /// names, as far as the file has them (<see cref="GeneralSettings.ApplyTo(IEngineSettings, InflationSetting?, TaxSetting?)"/>).
    /// </summary>
    /// <param name="engine">The engine; it gets copies.</param>
    /// <exception cref="ArgumentNullException"><paramref name="engine"/> is <see langword="null"/>.</exception>
    public void Apply(IEngineSettings engine) => throw new NotImplementedException();

    /// <summary>A copy of an engine that has taken its settings (<see cref="Apply"/>), to check or calculate.</summary>
    /// <param name="engine">The engine; it isn't changed.</param>
    /// <exception cref="ArgumentNullException"><paramref name="engine"/> is <see langword="null"/>.</exception>
    public IEngineSettings Resolve(IEngineSettings engine) => throw new NotImplementedException();

    /// <summary>
    /// Every combination of the engines, tax settings and inflation settings named: engine by engine, then tax setting by tax
    /// setting, then inflation setting by inflation setting. The count is always engines × tax settings × inflation
    /// settings: an engine that can't pay taxes runs once for every tax setting too.
    /// </summary>
    /// <param name="engines">The engines' names; <see langword="null"/> for every engine.</param>
    /// <param name="taxSettings">The tax settings' names; <see langword="null"/> for each engine's own.</param>
    /// <param name="inflationSettings">The inflation settings' names; <see langword="null"/> for each engine's own.</param>
    /// <returns>The runs, each with a copy of its engine that has taken the run's settings.</returns>
    /// <exception cref="ArgumentException">A name isn't in the file.</exception>
    public IReadOnlyList<SettingsRun> Runs(
        IReadOnlyList<string>? engines = null,
        IReadOnlyList<string>? taxSettings = null,
        IReadOnlyList<string>? inflationSettings = null) => throw new NotImplementedException();

    /// <summary>The settings of a page part; <see langword="null"/> when this file doesn't hold them.</summary>
    private IEngineSettings? PageOf(SettingsPart part) => part switch
    {
        SettingsPart.CompoundInterest => CompoundInterest,
        SettingsPart.Mortgage => Mortgage,
        SettingsPart.Pension => Pension,
        SettingsPart.Loan => Loan,
        SettingsPart.Plan => Plan,
        _ => null,
    };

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
            var presets = TaxPresets ?? new OwnTaxPresets();
            file[GeneralKey] = GeneralNode(General, presets);
            file[TaxPresetsKey] = Node(presets);
        }

        var pages = new JsonObject();
        foreach (var (part, key, _) in Pages)
        {
            if (PageNode(part) is { } page)
            {
                pages[key] = page;
            }
        }

        if (pages.Count > 0)
        {
            file[PagesKey] = pages;
        }

        return file;
    }

    /// <summary>A part as the file writes it, compactly, to compare; <see langword="null"/> when this file doesn't hold it.</summary>
    private string? Written(SettingsPart part) =>
        part == SettingsPart.SettingsPage
            ? General is null ? null : Write(GeneralNode(General, TaxPresets ?? new OwnTaxPresets()), Compact)
            : PageNode(part) is { } page ? Write(page, Compact) : null;

    /// <summary>A page as the file writes it; <see langword="null"/> when this file doesn't hold it.</summary>
    private JsonObject? PageNode(SettingsPart part) => part switch
    {
        SettingsPart.CompoundInterest => PageNode(CompoundInterest),
        SettingsPart.Mortgage => PageNode(Mortgage),
        SettingsPart.Pension => PageNode(Pension),
        SettingsPart.Loan => PageNode(Loan),
        SettingsPart.Plan => PageNode(Plan),
        _ => null,
    };

    /// <summary>A page without what it takes from the Settings page.</summary>
    private static JsonObject? PageNode<TSettings>(TSettings? page)
        where TSettings : class, IEngineSettings
    {
        if (page is null)
        {
            return null;
        }

        var node = Node(page);
        foreach (var name in Applied)
        {
            node.Remove(name);
        }

        return node;
    }

    /// <summary>The shared settings, without rules the site can rebuild from where they came from.</summary>
    private static JsonObject GeneralNode(GeneralSettings general, OwnTaxPresets presets)
    {
        var node = Node(general);
        if (!general.TaxRulesChanged && general.TaxChoice is not null && Rebuilt(general.TaxChoice, presets) is not null)
        {
            node.Remove(TaxRulesKey);
        }

        return node;
    }

    /// <summary>The rules of a choice, from the site's figures or from the presets given; <see langword="null"/> when there are none.</summary>
    private static TaxSystemData? Rebuilt(TaxChoice choice, OwnTaxPresets presets)
    {
        try
        {
            return new TaxPresetCatalog(presets).RulesOf(choice);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// For each preset of the file, whether it's added to those here, or replaces a different one with the same name (as
    /// it's named here).
    /// </summary>
    private static (IReadOnlyList<string> Added, IReadOnlyList<string> Replaced) Joined(OwnTaxPresets? incoming, OwnTaxPresets? here)
    {
        var added = new List<string>();
        var replaced = new List<string>();
        foreach (var preset in incoming?.Presets ?? [])
        {
            var existing = here?.Presets.Find(other => TaxPresetCatalog.SameName(other.Name, preset.Name));
            if (existing is null)
            {
                added.Add(preset.Name);
            }
            else if (Written(existing) != Written(preset))
            {
                replaced.Add(existing.Name);
            }
        }

        return (added, replaced);
    }

    /// <summary>A preset of one's own as JSON, to compare.</summary>
    private static string Written(OwnTaxPreset preset) => Write(Node(new OwnTaxPresets { Presets = [preset] }), Compact);

    /// <summary>A page after an import: the file's, with the shared settings, when it's chosen; the one here otherwise.</summary>
    private static TSettings? Imported<TSettings>(
        HashSet<SettingsPart> chosen, SettingsPart part, TSettings? mine, TSettings? here, GeneralSettings? shared)
        where TSettings : class, IEngineSettings
    {
        if (!chosen.Contains(part))
        {
            return here;
        }

        var page = Copy(mine)!;
        shared?.ApplyTo(page);
        return page;
    }

    /// <summary>The Settings page's part: the shared settings and the presets of one's own, read together.</summary>
    private static void ReadSettingsPage(JsonObject file, SettingsFile read, Dictionary<SettingsPart, ImportProblem> problems)
    {
        var hasGeneral = file.TryGetPropertyValue(GeneralKey, out var generalNode);
        var hasPresets = file.TryGetPropertyValue(TaxPresetsKey, out var presetsNode);
        if (!hasGeneral && !hasPresets)
        {
            return;
        }

        if (generalNode is not JsonObject general || (hasPresets && presetsNode is not JsonObject))
        {
            problems[SettingsPart.SettingsPage] = ImportProblem.Damaged;
            return;
        }

        var presetsObject = presetsNode as JsonObject;
        if ((VersionProblem(general) ?? (presetsObject is null ? null : VersionProblem(presetsObject))) is { } problem)
        {
            problems[SettingsPart.SettingsPage] = problem;
            return;
        }

        try
        {
            var presets = presetsObject is null ? new OwnTaxPresets() : Deserialize<OwnTaxPresets>(presetsObject);
            var settings = Deserialize<GeneralSettings>(general);
            if (!UsableNames(presets) || !WholeRules(general, settings, presets))
            {
                problems[SettingsPart.SettingsPage] = ImportProblem.Damaged;
                return;
            }

            // Checks walk every value: when they can't, a page couldn't either.
            _ = settings.Check();
            foreach (var preset in presets.Presets)
            {
                _ = TaxRulesChecks.Check(preset.Rules, nameof(OwnTaxPreset.Rules));
            }

            read.General = settings;
            read.TaxPresets = presets;
        }
        catch (Exception exception) when (IsDamage(exception))
        {
            problems[SettingsPart.SettingsPage] = ImportProblem.Damaged;
        }
    }

    /// <summary>
    /// Whether the shared settings have their tax rules: written out, or named by where they came from when they weren't
    /// changed and the site or the file's presets can rebuild them, which they then get.
    /// </summary>
    private static bool WholeRules(JsonObject node, GeneralSettings settings, OwnTaxPresets presets)
    {
        if (node.ContainsKey(TaxRulesKey))
        {
            return true;
        }

        if (settings.TaxRulesChanged || Rebuilt(settings.TaxChoice, presets) is not { } rules)
        {
            return false;
        }

        settings.TaxRules = rules;
        return true;
    }

    /// <summary>Whether every preset has a name the site can keep: given, short enough, and given once.</summary>
    private static bool UsableNames(OwnTaxPresets presets)
    {
        var catalog = new TaxPresetCatalog(new OwnTaxPresets());
        foreach (var preset in presets.Presets)
        {
            if (preset is null || catalog.CheckName(preset.Name).Count > 0)
            {
                return false;
            }

            catalog.Own.Presets.Add(preset);
        }

        return true;
    }

    /// <summary>One page's part; <see langword="null"/> when the file doesn't hold it or it can't be imported.</summary>
    private static TSettings? ReadPage<TSettings>(JsonObject pages, SettingsPart part, Dictionary<SettingsPart, ImportProblem> problems)
        where TSettings : class, IEngineSettings
    {
        var (_, key, engine) = Pages.Single(page => page.Part == part);
        if (!pages.TryGetPropertyValue(key, out var node))
        {
            return null;
        }

        if (node is not JsonObject page || (page.TryGetPropertyValue(EngineKey, out var named) && !IsText(named, engine.ToString())))
        {
            problems[part] = ImportProblem.Damaged;
            return null;
        }

        if (VersionProblem(page) is { } problem)
        {
            problems[part] = problem;
            return null;
        }

        try
        {
            var settings = Deserialize<TSettings>(page);

            // Checks walk every value: when they can't, the page couldn't either.
            _ = settings.Check();
            return settings;
        }
        catch (Exception exception) when (IsDamage(exception))
        {
            problems[part] = ImportProblem.Damaged;
            return null;
        }
    }

    /// <summary>What a part's version says: nothing when it's one this site reads, or none is given.</summary>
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

    /// <summary>The errors that mean a part doesn't hold what it should, as a file from outside may not.</summary>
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
            ?? throw new JsonException("The part holds no settings.");

    /// <summary>Settings as JSON nodes, as <see cref="RunnerJson"/> writes them.</summary>
    private static JsonObject Node<TSettings>(TSettings settings)
        where TSettings : class, ISettings =>
        JsonNode.Parse(RunnerJson.Serialize(settings))!.AsObject();

    /// <summary>A copy of settings of their own, through their JSON.</summary>
    [return: NotNullIfNotNull(nameof(settings))]
    private static TSettings? Copy<TSettings>(TSettings? settings)
        where TSettings : class, ISettings =>
        settings is null ? null : RunnerJson.Deserialize<TSettings>(RunnerJson.Serialize(settings));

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
