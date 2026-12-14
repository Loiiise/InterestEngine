namespace InterestEngine.Runner;

/// <summary>
/// What reading a settings file or a link gave (<see cref="SettingsFile.Read"/>, <see cref="SettingsFile.ReadLinkData"/>):
/// the parts that could be read, and why the others can't be imported. Reading imports nothing;
/// <see cref="SettingsFile.ImportInto(SettingsFile, IEnumerable{SettingsItem})"/> does.
/// </summary>
public sealed class SettingsImport
{
    /// <summary>A file that can't be imported at all.</summary>
    internal SettingsImport(ImportProblem problem)
    {
        Problem = problem;
        File = new SettingsFile();
        PartProblems = new Dictionary<SettingsPart, ImportProblem>();
    }

    /// <summary>A file that could be read, with the parts that couldn't.</summary>
    internal SettingsImport(SettingsFile file, IReadOnlyDictionary<SettingsPart, ImportProblem> problems)
    {
        File = file;
        PartProblems = problems;
    }

    /// <summary>
    /// The problem of the file as a whole, which then holds nothing to import; <see langword="null"/> when it could be read.
    /// </summary>
    public ImportProblem? Problem { get; }

    /// <summary>
    /// The parts that could be read, with the date the file was exported on; nothing when the file as a whole has a problem.
    /// </summary>
    public SettingsFile File { get; }

    /// <summary>The parts the file holds that can't be imported, each with why.</summary>
    public IReadOnlyDictionary<SettingsPart, ImportProblem> PartProblems { get; }

    /// <summary>
    /// The items the file holds that can't be imported, each with why, in the order of the file; a list that can't be read
    /// at all is one problem.
    /// </summary>
    public IReadOnlyList<ItemProblem> Problems => [];

    /// <summary>The items that could be read, in the order of <see cref="SettingsFile.Items"/>.</summary>
    public IReadOnlyList<SettingsItem> Items => throw new NotImplementedException();

    /// <summary>
    /// Every part the file holds, whether it can be imported or not, in the order of <see cref="SettingsPart"/>: what a page
    /// lists.
    /// </summary>
    public IReadOnlyList<SettingsPart> Parts =>
        Enum.GetValues<SettingsPart>().Where(part => File.Parts.Contains(part) || PartProblems.ContainsKey(part)).ToList();
}
