namespace InterestEngine.Core.Tests.TestSupport;

internal static class DecimalAssertions
{
    /// <summary>
    /// Compares to 20 significant digits. Going period by period and the closed-form oracles round differently in the
    /// last of decimal's 28-29 significant digits, so their outcomes can't be compared exactly.
    /// </summary>
    /// <param name="actual">The value to check.</param>
    /// <param name="expected">The expected value.</param>
    /// <param name="scale">
    /// The magnitude of the numbers that made up <paramref name="expected"/>, when that is larger than the value
    /// itself (for example when a large balance and large payments cancel out).
    /// </param>
    public static void ShouldBeApproximately(this decimal actual, decimal expected, decimal? scale = null)
    {
        var magnitude = Math.Max(Math.Abs(scale ?? expected), 1m);
        actual.ShouldBe(expected, magnitude * 1e-20m);
    }
}
