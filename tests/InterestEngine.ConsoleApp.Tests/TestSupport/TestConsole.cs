using System.Text;

namespace InterestEngine.ConsoleApp.Tests.TestSupport;

/// <summary>
/// The whole program in memory: it runs a command with string writers for its output, a temporary folder of its own as the
/// current folder, and a clock fixed at 7 December 2026, 14:32:07, in a time zone an hour ahead of UTC.
/// </summary>
internal sealed class TestConsole : IDisposable
{
    /// <summary>When every run starts unless <see cref="Time"/> says otherwise: 7 December 2026, 14:32:07, local time.</summary>
    public static readonly DateTimeOffset StartTime = new(2026, 12, 7, 14, 32, 7, TimeSpan.FromHours(1));

    /// <summary>The stamp of <see cref="StartTime"/> with the program's name: the start of every file name of a run.</summary>
    public const string Prefix = "2026-12-07-1432-interestengine-";

    public TestConsole()
    {
        Folder = Path.Combine(Path.GetTempPath(), "interestengine-tests", Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(Folder);
    }

    /// <summary>The current folder of every run: a temporary folder of this console's own.</summary>
    public string Folder { get; }

    /// <summary>The time on the clock; its offset is the local time zone.</summary>
    public DateTimeOffset Time { get; set; } = StartTime;

    /// <summary>What standard input holds.</summary>
    public string Input { get; set; } = "";

    /// <summary>The line end of standard output and error.</summary>
    public string NewLine { get; set; } = "\n";

    /// <summary>Whether standard output is a terminal; not unless set.</summary>
    public bool OutputIsTerminal { get; set; }

    /// <summary>Whether standard error is a terminal; not unless set.</summary>
    public bool ErrorIsTerminal { get; set; }

    /// <summary>The memory the program may use: 16 GB unless set.</summary>
    public long AvailableMemory { get; set; } = 16_000_000_000;

    /// <summary>How much slower than the Runner's estimates this computer is: twice as fast unless set.</summary>
    public double DeviceFactor { get; set; } = 0.5;

    /// <summary>Ctrl+C; the test's own token unless set.</summary>
    public CancellationToken Cancellation { get; set; } = TestContext.Current.CancellationToken;

    /// <summary>Called right before the calculation starts.</summary>
    public Action? CalculationStarting { get; set; }

    /// <summary>The environment of a run, with these writers for its output.</summary>
    public ConsoleEnvironment EnvironmentWith(TextWriter output, TextWriter error) => new()
    {
        Out = output,
        Error = error,
        In = new StringReader(Input),
        CurrentDirectory = Folder,
        OutputIsTerminal = OutputIsTerminal,
        ErrorIsTerminal = ErrorIsTerminal,
        Time = new FixedTimeProvider(Time),
        Cancellation = Cancellation,
        AvailableMemory = AvailableMemory,
        DeviceFactor = () => DeviceFactor,
        CalculationStarting = CalculationStarting,
    };

    /// <summary>Runs a command, the words after the program's name, and returns what it wrote and its exit code.</summary>
    public async Task<RunResult> RunAsync(params string[] args)
    {
        var output = new StringWriter { NewLine = NewLine };
        var error = new StringWriter { NewLine = NewLine };
        using var environment = EnvironmentWith(output, error);
        var exitCode = await ConsoleApplication.RunAsync(args, environment);
        return new RunResult(exitCode, output.ToString(), error.ToString());
    }

    /// <summary>The settings a command would calculate.</summary>
    public IEngineSettings SettingsOf(params string[] args)
    {
        using var environment = EnvironmentWith(TextWriter.Null, TextWriter.Null);
        return ConsoleApplication.SettingsOf(args, environment);
    }

    /// <summary>The runs a command would make, without calculating them.</summary>
    public RunSet RunsOf(params string[] args)
    {
        using var environment = EnvironmentWith(TextWriter.Null, TextWriter.Null);
        return ConsoleApplication.RunsOf(args, environment);
    }

    /// <summary>The message a command whose runs can't be made is refused with.</summary>
    public string RunsRefusal(params string[] args) => Should.Throw<UsageException>(() => RunsOf(args)).Message;

    /// <summary>The settings of a command for an engine, as that engine's settings.</summary>
    public TSettings SettingsOf<TSettings>(params string[] args)
        where TSettings : IEngineSettings =>
        SettingsOf(args).ShouldBeOfType<TSettings>();

    /// <summary>The message a command that can't be used is refused with.</summary>
    public string Refusal(params string[] args) => Should.Throw<UsageException>(() => SettingsOf(args)).Message;

    /// <summary>Every file in the folder, as paths from it with '/', in order.</summary>
    public IReadOnlyList<string> Files() =>
    [
        .. Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Folder, path).Replace('\\', '/'))
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>A file's text; the path is from the folder.</summary>
    public string Read(string path) => File.ReadAllText(Path.Combine(Folder, path), Encoding.UTF8);

    /// <summary>A file's bytes; the path is from the folder.</summary>
    public byte[] Bytes(string path) => File.ReadAllBytes(Path.Combine(Folder, path));

    /// <summary>A CSV file as a table; the path is from the folder.</summary>
    public CsvTable Table(string path, char separator = ';') => CsvTable.Parse(Read(path), separator);

    /// <summary>Writes a file in the folder, as if another program or an earlier run had.</summary>
    public void Write(string path, string text)
    {
        var full = Path.Combine(Folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Folder, recursive: true);
        }
        catch (IOException)
        {
            // A temporary folder left behind is harmless.
        }
    }
}

/// <summary>What a run wrote and returned.</summary>
internal sealed record RunResult(int ExitCode, string Out, string Error)
{
    /// <summary>Standard output's lines.</summary>
    public IReadOnlyList<string> OutLines => Text.Lines(Out);

    /// <summary>Standard error's lines.</summary>
    public IReadOnlyList<string> ErrorLines => Text.Lines(Error);

    /// <summary>The first line on standard output that holds the text.</summary>
    public string OutLineWith(string text) =>
        OutLines.FirstOrDefault(line => line.Contains(text, StringComparison.Ordinal))
            ?? throw new ShouldAssertException($"No line on standard output holds '{text}':\n{Out}");

    /// <summary>The summary's line of a label: the line that starts with the label and a space, after its indent.</summary>
    public string Line(string label) =>
        OutLines.FirstOrDefault(line => line.TrimStart().StartsWith(label + " ", StringComparison.Ordinal))
            ?? throw new ShouldAssertException($"No line on standard output starts with '{label}':\n{Out}");

    public override string ToString() => $"exit code {ExitCode}\n--- standard output\n{Out}\n--- standard error\n{Error}";
}

/// <summary>A clock that stands still, in a time zone with the offset of its time.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.CreateCustomTimeZone("Test", now.Offset, "Test", "Test");

    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();

    public override TimeZoneInfo LocalTimeZone => _zone;
}
