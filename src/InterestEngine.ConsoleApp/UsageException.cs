namespace InterestEngine.ConsoleApp;

/// <summary>
/// A command that can't be used as typed: the message says what is wrong and how to put it right, and the program exits
/// with <see cref="ExitCodes.Usage"/>.
/// </summary>
internal sealed class UsageException(string message) : Exception(message);
