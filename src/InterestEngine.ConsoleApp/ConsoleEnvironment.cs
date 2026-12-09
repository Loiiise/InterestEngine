using InterestEngine.Runner;

namespace InterestEngine.ConsoleApp;

/// <summary>
/// Everything the program sees of the world: standard output, error and input, the current folder, whether the output
/// goes to a terminal, the clock, Ctrl+C, the memory it may use and how fast this computer calculates. The tests pass
/// string writers, a temporary folder and a fixed time, and run the whole program in memory.
/// </summary>
internal sealed class ConsoleEnvironment : IDisposable
{
    private readonly IDisposable? _owned;

    /// <summary>Creates an environment; <paramref name="owned"/> is disposed with it.</summary>
    public ConsoleEnvironment(IDisposable? owned = null) => _owned = owned;

    /// <summary>Standard output: the summary, help, and with <c>-o -</c> the table.</summary>
    public required TextWriter Out { get; init; }

    /// <summary>Standard error: mistakes, warnings and progress.</summary>
    public required TextWriter Error { get; init; }

    /// <summary>Standard input, for <c>--settings -</c>.</summary>
    public TextReader In { get; init; } = TextReader.Null;

    /// <summary>The folder files are written to unless <c>-o</c> says otherwise, and that relative paths start from.</summary>
    public required string CurrentDirectory { get; init; }

    /// <summary>Whether standard output is a terminal rather than a file or a pipe.</summary>
    public bool OutputIsTerminal { get; init; }

    /// <summary>Whether standard error is a terminal, where a progress line can be updated in place.</summary>
    public bool ErrorIsTerminal { get; init; }

    /// <summary>The clock: the stamp in the file names, this year as the start year, and the times of <c>--verbose</c>.</summary>
    public TimeProvider Time { get; init; } = TimeProvider.System;

    /// <summary>Cancelled by Ctrl+C: the calculation stops at the next random future and nothing is written.</summary>
    public CancellationToken Cancellation { get; init; }

    /// <summary>The memory the program may use, in bytes: the computer's, or a container's limit.</summary>
    public long AvailableMemory { get; init; } = long.MaxValue;

    /// <summary>How much slower this computer calculates than the Runner's estimates assume (<see cref="RunEstimate"/>); measured when first asked.</summary>
    public Func<double> DeviceFactor { get; init; } = () => 1d;

    /// <summary>Called right before the calculation starts; a test stands in for a calculation that runs out of memory with it.</summary>
    public Action? CalculationStarting { get; init; }

    /// <summary>The real console, the current folder, the system clock, Ctrl+C and this computer's memory and speed.</summary>
    public static ConsoleEnvironment System()
    {
        var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            // The first Ctrl+C stops the calculation and lets the program say so; a second one ends it at once.
            if (!stop.IsCancellationRequested)
            {
                e.Cancel = true;
                stop.Cancel();
            }
        };

        var factor = new Lazy<double>(() => RunEstimate.MeasureDevice(TimeSpan.FromMilliseconds(50)));
        return new ConsoleEnvironment(stop)
        {
            Out = Console.Out,
            Error = Console.Error,
            In = Console.In,
            CurrentDirectory = Environment.CurrentDirectory,
            OutputIsTerminal = !Console.IsOutputRedirected,
            ErrorIsTerminal = !Console.IsErrorRedirected,
            Time = TimeProvider.System,
            Cancellation = stop.Token,
            AvailableMemory = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            DeviceFactor = () => factor.Value,
        };
    }

    /// <inheritdoc />
    public void Dispose() => _owned?.Dispose();
}
