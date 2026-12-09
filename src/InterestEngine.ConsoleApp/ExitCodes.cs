namespace InterestEngine.ConsoleApp;

/// <summary>What the program returns to the shell, so a script can tell how a run went.</summary>
internal static class ExitCodes
{
    /// <summary>Done: the run was written, or help or the version shown.</summary>
    public const int Done = 0;

    /// <summary>The settings break a rule of the engine, or the calculation outgrew decimals or memory.</summary>
    public const int Settings = 1;

    /// <summary>The command can't be used: an unknown engine or flag, a value that can't be read, missing or that wouldn't count.</summary>
    public const int Usage = 2;

    /// <summary>A file can't be read or written.</summary>
    public const int Files = 3;

    /// <summary>Stopped with Ctrl+C, the shells' usual code for it (128 + SIGINT): nothing is written.</summary>
    public const int Stopped = 130;
}
