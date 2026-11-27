using System.Globalization;
using InterestEngine.Runner;

namespace InterestEngine.Web.Browser;

/// <summary>
/// How fast this device is, as the factor <see cref="RunEstimate"/> corrects its estimates with. The first estimate
/// measures it with a short sample of random futures (<see cref="RunEstimate.MeasureDevice"/>); after that, every
/// calculation with random futures that ran long enough with the page in sight measures it again, cancelled ones
/// included. The browser remembers it.
/// </summary>
public sealed class DeviceSpeed(BrowserStorage storage)
{
    // Since random futures became optional the factor is measured differently, so a factor stored before is left behind.
    private const string StorageKey = "interestengine.deviceFactor.v2";

    /// <summary>How long the sample measures: long enough for a browser's coarse clock, too short to notice.</summary>
    private static readonly TimeSpan SampleDuration = TimeSpan.FromMilliseconds(60);

    /// <summary>The shortest calculation worth learning from: below it, the time is mostly the page itself.</summary>
    private static readonly TimeSpan ShortestMeasured = TimeSpan.FromMilliseconds(250);

    private double? _factor;

    /// <summary>The factor: the remembered one, or measured with the sample when this device has none yet.</summary>
    public double Factor => _factor ??= Remembered() ?? Remember(RunEstimate.MeasureDevice(SampleDuration));

    /// <summary>Starts watching a calculation, to learn from it when it ends.</summary>
    public Watch Start() => new(storage.TimesHidden());

    /// <summary>Learns from a finished calculation with random futures.</summary>
    /// <param name="watch">What <see cref="Start"/> gave when it started.</param>
    /// <param name="estimated">The estimate with a factor of 1.</param>
    /// <param name="actual">How long it took.</param>
    public void Finished(Watch watch, TimeSpan estimated, TimeSpan actual)
    {
        if (actual >= ShortestMeasured && StayedInSight(watch))
        {
            Remember(RunEstimate.MeasuredFactor(estimated, actual));
        }
    }

    /// <summary>Learns from a cancelled calculation, by how far its random futures got.</summary>
    /// <param name="watch">What <see cref="Start"/> gave when it started.</param>
    /// <param name="settings">The settings as they were calculated.</param>
    /// <param name="progress">Its last progress; <see langword="null"/> when no future was done.</param>
    public void Cancelled<TReport>(Watch watch, IEngineSettings settings, RunProgress<TReport>? progress)
        where TReport : class
    {
        if (progress is { RunsDone: > 0 } && progress.Elapsed >= ShortestMeasured && StayedInSight(watch))
        {
            Remember(RunEstimate.MeasuredFactor(settings, progress));
        }
    }

    // A hidden page is slowed down, so what it measures says little about the device.
    private bool StayedInSight(Watch watch) => watch.TimesHidden >= 0 && storage.TimesHidden() == watch.TimesHidden;

    private double? Remembered() =>
        double.TryParse(storage.Get(StorageKey), NumberStyles.Float, CultureInfo.InvariantCulture, out var factor) && factor > 0
            ? factor
            : null;

    private double Remember(double factor)
    {
        _factor = factor;
        storage.Set(StorageKey, factor.ToString(CultureInfo.InvariantCulture));
        return factor;
    }

    /// <summary>What a calculation started from: how often the page had been out of sight, or −1 while it was.</summary>
    /// <param name="TimesHidden">The count from <see cref="BrowserStorage.TimesHidden"/>.</param>
    public readonly record struct Watch(int TimesHidden);
}
