namespace InterestEngine.Runner;

/// <summary>
/// Everything a visitor set on the site, to keep or to take to another device: the Settings page (the shared settings and
/// the presets of one's own) and the settings of every page, as a file (<see cref="ToJson"/>) or as what a link carries
/// (<see cref="ToLinkData"/>). Every part is optional: a file holds the parts chosen when it was exported
/// (<see cref="Only"/>).
/// </summary>
/// <remarks>
/// <para>
/// Results aren't in it: a page calculates them again. The random futures take the same seed, so they usually come out the
/// same, unless the site changed in between.
/// </para>
/// <para>
/// Everything is written once. A page leaves out what it takes from the Settings page (what
/// <see cref="GeneralSettings.ApplyTo"/> copies in), and tax rules that weren't changed are named by where they came from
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
    public IReadOnlyList<SettingsPart> Parts => throw new NotImplementedException();

    /// <summary>What a new visitor has: the default shared settings, no presets of one's own, and every page's example.</summary>
    public static SettingsFile Examples() => throw new NotImplementedException();

    /// <summary>A copy with only the chosen parts, of those it holds: what an export writes.</summary>
    /// <param name="parts">The parts to keep.</param>
    /// <returns>A file of settings of its own, so changing one leaves the other as it is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parts"/> is <see langword="null"/>.</exception>
    public SettingsFile Only(IEnumerable<SettingsPart> parts) => throw new NotImplementedException();

    /// <summary>
    /// The file: JSON, indented so it can be read and compared, with the marker, the version and the parts it holds. A page
    /// leaves out what it takes from the Settings page, and unchanged tax rules the site can rebuild are named, not written
    /// out.
    /// </summary>
    public string ToJson() => throw new NotImplementedException();

    /// <summary>
    /// What a link carries, after <c>#settings=</c>: the same JSON as <see cref="ToJson"/>, written compactly, compressed
    /// (Deflate) and in base64url, so it can stand in a link as it is.
    /// </summary>
    public string ToLinkData() => throw new NotImplementedException();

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
    public static SettingsImport Read(string json) => throw new NotImplementedException();

    /// <summary>
    /// Reads what a link carries (<see cref="ToLinkData"/>), as <see cref="Read"/> reads a file. Data that isn't base64url
    /// or can't be unpacked isn't settings; data that unpacks to more than <see cref="MaximumLength"/> is too large.
    /// </summary>
    /// <param name="data">What the link carries after <c>#settings=</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="data"/> is <see langword="null"/>.</exception>
    public static SettingsImport ReadLinkData(string data) => throw new NotImplementedException();

    /// <summary>
    /// For each part this file holds, what importing it would do to <paramref name="here"/>, in the order of
    /// <see cref="Parts"/>.
    /// </summary>
    /// <param name="here">What this device has: every part, with the example where a page holds nothing.</param>
    /// <exception cref="ArgumentNullException"><paramref name="here"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<PartComparison> CompareWith(SettingsFile here) => throw new NotImplementedException();

    /// <summary>
    /// What this device has after importing the chosen parts of this file. The Settings page replaces the shared settings
    /// here and adds its presets of one's own to those here, replacing one with the same name; rules from a preset of one's
    /// own that this file doesn't hold count as changed; then rules that weren't changed follow their preset
    /// (<see cref="TaxPresetCatalog.Refresh"/>). Each chosen page replaces the page here and takes the shared settings it
    /// then has (<see cref="GeneralSettings.ApplyTo"/>). A part not chosen, or not in this file, stays as it is.
    /// </summary>
    /// <param name="here">What this device has; it isn't changed.</param>
    /// <param name="parts">The parts to import.</param>
    /// <returns>A new file of settings of its own: nothing in it is shared with this file or with <paramref name="here"/>.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public SettingsFile ImportInto(SettingsFile here, IEnumerable<SettingsPart> parts) => throw new NotImplementedException();
}
