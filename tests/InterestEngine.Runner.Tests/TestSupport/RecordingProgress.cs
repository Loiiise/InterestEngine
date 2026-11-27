namespace InterestEngine.Runner.Tests.TestSupport;

/// <summary>
/// An <see cref="IProgress{T}"/> that records every report as it comes, on the runner's own thread, unlike
/// <see cref="Progress{T}"/>, which posts them.
/// </summary>
internal sealed class RecordingProgress<T>(Action<T>? onReport = null) : IProgress<T>
{
    public List<T> Reports { get; } = [];

    public void Report(T value)
    {
        Reports.Add(value);
        onReport?.Invoke(value);
    }
}

/// <summary>Shorthands for the tests' cancellation token and for exceptions of a type or one derived from it.</summary>
internal static class Test
{
    public static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TException Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new ShouldAssertException($"Expected {typeof(TException).Name}, but nothing was thrown.");
    }

    public static async Task<TException> ThrowsAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new ShouldAssertException($"Expected {typeof(TException).Name}, but nothing was thrown.");
    }
}
