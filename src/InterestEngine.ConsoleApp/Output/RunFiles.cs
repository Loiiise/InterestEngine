using System.Text;

namespace InterestEngine.ConsoleApp;

/// <summary>A file or folder that can't be read or written: the message says which and why.</summary>
internal sealed class FilesException(string message) : Exception(message);

/// <summary>
/// The files of one run: their names, decided before the calculation so a long path is warned about in time, and their
/// writing afterwards. Every name starts with the stamp of the minute the run started and the program's name; when any
/// of the run's names is taken, the whole run takes the next number, so no run replaces a file (unless
/// <c>--no-prefix</c> asks for short names, which the next run replaces). A file is written in full under a temporary
/// name and only then gets its own, so no file is ever half written. With <c>--save-raw-output</c> every table has a raw
/// twin right after it, with every column and <c>_raw</c> before its extension.
/// </summary>
internal sealed class RunFiles
{
    /// <summary>The longest whole path some Windows programs open.</summary>
    public const int LongestPath = 218;

    private readonly OutputOptions _options;
    private readonly IReadOnlyList<RunFile> _files;
    private readonly string _stamp;
    private readonly int? _fixed;

    /// <param name="options">Where and how the run writes.</param>
    /// <param name="environment">The folder and the clock.</param>
    /// <param name="kinds">The tables, then the text files.</param>
    /// <param name="number">
    /// The number every run of the command takes, when it has more than one, so their names stay together; <see langword="null"/>
    /// for the first number whose names are all free.
    /// </param>
    public RunFiles(OutputOptions options, ConsoleEnvironment environment, IReadOnlyList<FileKind> kinds, int? number = null)
    {
        _fixed = number;
        _options = options;
        _files = [.. kinds.SelectMany(kind => options.SaveRawOutput && Calculation.IsTable(kind)
            ? new[] { new RunFile(kind, Raw: false), new RunFile(kind, Raw: true) }
            : [new RunFile(kind, Raw: false)])];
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
        _files.Select(file => (Shown(file), Path.Combine(Folder, Relative(file, Number)).Length)).Where(path => path.Item2 > LongestPath);

    /// <summary>Takes the first number whose names are all free, again just before writing; a number given stays.</summary>
    public void Renumber()
    {
        if (_fixed is { } given)
        {
            Number = given;
            return;
        }

        var number = 1;
        while (Taken(number))
        {
            number++;
        }

        Number = number;
    }

    /// <summary>A file's path as the summary shows it: from the folder as typed.</summary>
    public string Shown(FileKind kind) => Shown(new RunFile(kind, Raw: false));

    /// <summary>
    /// Writes the tables, each followed by its raw twin with <c>--save-raw-output</c>, and the text files, each in full
    /// under a temporary name, then gives them all their names, so a run leaves every file or none.
    /// </summary>
    /// <param name="tables">The tables.</param>
    /// <param name="style">How the tables write their fields, and the columns they keep; a raw twin keeps every column.</param>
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
        var runFolder = Path.Combine(Folder, Prefix(Number) + FolderName);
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
                WriteTable(table, new RunFile(table.Kind, Raw: false), style);
                if (_options.SaveRawOutput)
                {
                    WriteTable(table, new RunFile(table.Kind, Raw: true), style with { Columns = null });
                }
            }

            written.AddRange(texts.Select(kind => new WrittenFile(Shown(kind), Calculation.Description(kind), null)));
            foreach (var kind in texts)
            {
                var text = textOf(written, kind);
                WriteFile(new RunFile(kind, Raw: false), writer => writer.Write(text));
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

        void WriteTable(TableFile table, RunFile file, CsvStyle tableStyle)
        {
            var rows = 0;
            WriteFile(file, writer => rows = table.Write(writer, tableStyle));
            var description = Calculation.Description(table.Kind);
            written.Add(new WrittenFile(Shown(file), file.Raw ? $"{description} with every column" : description, rows));
        }

        // Writes a file in full under a temporary name next to where it goes, in UTF-8 without a byte order mark.
        void WriteFile(RunFile file, Action<TextWriter> write)
        {
            var target = Path.Combine(Folder, Relative(file, Number));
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

    /// <summary>A file's path as the summary shows it: from the folder as typed.</summary>
    private string Shown(RunFile file) =>
        _options.Folder.Length == 0 ? Relative(file, Number) : Path.Combine(_options.Folder, Relative(file, Number));

    /// <summary>A file's path from the folder: a raw twin has <c>_raw</c> before its extension.</summary>
    private string Relative(RunFile file, int number)
    {
        var name = _options.Name + Calculation.Suffix(file.Kind) + (file.Raw ? "_raw" : "") + Calculation.Extension(file.Kind);
        return _options.NoPrefix ? name
            : _options.RunFolder ? Path.Combine(Prefix(number) + FolderName, name)
            : Prefix(number) + name;
    }

    /// <summary>The name of the run's folder after the prefix (<c>--run-folder</c>).</summary>
    private string FolderName => _options.FolderName ?? _options.Name;

    /// <summary>Whether any of the run's names with a number is taken, by a file or a folder.</summary>
    public bool Taken(int number)
    {
        if (_options.NoPrefix)
        {
            return false;
        }

        if (_options.RunFolder)
        {
            var folder = Path.Combine(Folder, Prefix(number) + FolderName);
            return Directory.Exists(folder) || File.Exists(folder);
        }

        return _files.Any(file =>
        {
            var path = Path.Combine(Folder, Relative(file, number));
            return File.Exists(path) || Directory.Exists(path);
        });
    }

    /// <summary>A file of the run: what it holds, and for a table whether it's the raw twin, with every column.</summary>
    private readonly record struct RunFile(FileKind Kind, bool Raw);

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
