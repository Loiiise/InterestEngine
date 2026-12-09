using System.Text;

namespace InterestEngine.ConsoleApp;

/// <summary>A file or folder that can't be read or written: the message says which and why.</summary>
internal sealed class FilesException(string message) : Exception(message);

/// <summary>
/// The files of one run: their names, decided before the calculation so a long path is warned about in time, and their
/// writing afterwards. Every name starts with the stamp of the minute the run started and the program's name; when any
/// of the run's names is taken, the whole run takes the next number, so no run replaces a file (unless
/// <c>--no-prefix</c> asks for short names, which the next run replaces). A file is written in full under a temporary
/// name and only then gets its own, so no file is ever half written.
/// </summary>
internal sealed class RunFiles
{
    /// <summary>The longest whole path some Windows programs open.</summary>
    public const int LongestPath = 218;

    private readonly OutputOptions _options;
    private readonly IReadOnlyList<FileKind> _kinds;
    private readonly string _stamp;

    public RunFiles(OutputOptions options, ConsoleEnvironment environment, IReadOnlyList<FileKind> kinds)
    {
        _options = options;
        _kinds = kinds;
        _stamp = RunNames.Stamp(environment.Time.GetLocalNow().DateTime);
        Folder = options.Folder.Length == 0 ? environment.CurrentDirectory : Path.GetFullPath(options.Folder, environment.CurrentDirectory);
        Renumber();
    }

    /// <summary>The folder the files go in, in full.</summary>
    public string Folder { get; }

    /// <summary>The run's number in its minute: 1 for the first, which the names leave out.</summary>
    public int Number { get; private set; }

    /// <summary>Whether a file stands where the folder should be made.</summary>
    public bool FolderIsAFile => File.Exists(Folder);

    /// <summary>The folder as typed, for messages.</summary>
    public string FolderShown => _options.Folder.Length == 0 ? "." : _options.Folder;

    /// <summary>The files whose whole path is longer than <see cref="LongestPath"/>, as shown, with their length.</summary>
    public IEnumerable<(string Path, int Length)> LongPaths =>
        _kinds.Select(kind => (Shown(kind), Path.Combine(Folder, Relative(kind, Number)).Length)).Where(path => path.Item2 > LongestPath);

    /// <summary>Takes the first number whose names are all free, again just before writing.</summary>
    public void Renumber()
    {
        var number = 1;
        while (Taken(number))
        {
            number++;
        }

        Number = number;
    }

    /// <summary>A file's path as the summary shows it: from the folder as typed.</summary>
    public string Shown(FileKind kind) =>
        _options.Folder.Length == 0 ? Relative(kind, Number) : Path.Combine(_options.Folder, Relative(kind, Number));

    /// <summary>
    /// Writes the tables and the text files, each in full under a temporary name, then gives them all their names, so a
    /// run leaves every file or none.
    /// </summary>
    /// <param name="tables">The tables.</param>
    /// <param name="style">How the tables write their fields.</param>
    /// <param name="texts">The text files after the tables: the settings that ran and the summary.</param>
    /// <param name="textOf">
    /// A text file's text, given every file the run writes; the summary lists them. It's asked after the tables are written,
    /// so their rows are known.
    /// </param>
    /// <returns>The files written, the tables with their rows.</returns>
    /// <exception cref="FilesException">A folder can't be made or a file can't be written; nothing is left behind.</exception>
    public IReadOnlyList<WrittenFile> Write(
        IReadOnlyList<TableFile> tables, CsvStyle style, IReadOnlyList<FileKind> texts, Func<IReadOnlyList<WrittenFile>, FileKind, string> textOf)
    {
        var temporary = new List<string>();
        var targets = new List<string>();
        var written = new List<WrittenFile>();
        var madeRunFolder = false;
        var runFolder = Path.Combine(Folder, Prefix(Number) + _options.Name);
        try
        {
            Directory.CreateDirectory(Folder);
            if (_options.RunFolder)
            {
                madeRunFolder = !Directory.Exists(runFolder);
                Directory.CreateDirectory(runFolder);
            }

            foreach (var table in tables)
            {
                var rows = 0;
                WriteFile(table.Kind, writer => rows = table.Write(writer, style));
                written.Add(new WrittenFile(Shown(table.Kind), Calculation.Description(table.Kind), rows));
            }

            written.AddRange(texts.Select(kind => new WrittenFile(Shown(kind), Calculation.Description(kind), null)));
            foreach (var kind in texts)
            {
                var text = textOf(written, kind);
                WriteFile(kind, writer => writer.Write(text));
            }

            for (var index = 0; index < temporary.Count; index++)
            {
                File.Move(temporary[index], targets[index], overwrite: _options.NoPrefix);
                temporary[index] = "";
            }

            return written;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            foreach (var temp in temporary.Where(temp => temp.Length > 0))
            {
                TryDelete(temp);
            }

            if (madeRunFolder && Directory.Exists(runFolder) && !Directory.EnumerateFileSystemEntries(runFolder).Any())
            {
                Directory.Delete(runFolder);
            }

            throw File.Exists(Folder)
                ? new FilesException($"The folder '{FolderShown}' can't be made: a file has that name. Choose another folder with -o.")
                : new FilesException($"The files can't be written in '{FolderShown}': {exception.Message} Nothing was written.");
        }

        // Writes a file in full under a temporary name next to where it goes, in UTF-8 without a byte order mark.
        void WriteFile(FileKind kind, Action<TextWriter> write)
        {
            var target = Path.Combine(Folder, Relative(kind, Number));
            var temp = Path.Combine(Path.GetDirectoryName(target)!, $".interestengine-{Guid.NewGuid():N}.tmp");
            temporary.Add(temp);
            targets.Add(target);
            using var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write);
            using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            write(writer);
        }
    }

    /// <summary>The start of every file name of the run: the stamp, the number after the first, and the program's name.</summary>
    private string Prefix(int number) =>
        number == 1 ? $"{_stamp}-interestengine-" : $"{_stamp}-{number}-interestengine-";

    /// <summary>A file's path from the folder.</summary>
    private string Relative(FileKind kind, int number)
    {
        var file = _options.Name + Calculation.Suffix(kind) + Calculation.Extension(kind);
        return _options.NoPrefix ? file
            : _options.RunFolder ? Path.Combine(Prefix(number) + _options.Name, file)
            : Prefix(number) + file;
    }

    /// <summary>Whether any of the run's names with a number is taken, by a file or a folder.</summary>
    private bool Taken(int number)
    {
        if (_options.NoPrefix)
        {
            return false;
        }

        if (_options.RunFolder)
        {
            var folder = Path.Combine(Folder, Prefix(number) + _options.Name);
            return Directory.Exists(folder) || File.Exists(folder);
        }

        return _kinds.Any(kind =>
        {
            var path = Path.Combine(Folder, Relative(kind, number));
            return File.Exists(path) || Directory.Exists(path);
        });
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A temporary file that can't be deleted starts with a dot and is harmless.
        }
    }
}
