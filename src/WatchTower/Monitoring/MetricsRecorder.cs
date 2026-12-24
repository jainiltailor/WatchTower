using Prometheus;
using WatchTower.Checks;

namespace WatchTower.Monitoring;

/// <summary>
/// Turns check results into Prometheus metrics. Labels are only the target name and the failure reason,
/// both from fixed lists, so the number of time series stays small and known.
/// </summary>
public sealed class MetricsRecorder : ICheckResultSink
{
    /// <summary>
    /// Response-time buckets in seconds (JK's choice). Prometheus can only estimate percentiles between
    /// bucket edges, so the edges sit where decisions are made:
    /// <list type="bullet">
    /// <item>0.05 to 0.25: a healthy API on the same network answers in tens of milliseconds;</item>
    /// <item>0.5 and 1: the slow-response alert fires when the 95th percentile passes 1 second;</item>
    /// <item>2.5 and 5: slow but still answering, up to the default 5-second timeout;</item>
    /// <item>10: the longest timeout a target may set in the sample config.</item>
    /// </list>
    /// Nine buckets per target keeps the number of time series small.
    /// </summary>
    public static readonly double[] DurationBuckets = [0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10];

    private readonly Gauge up;
    private readonly Histogram duration;
    private readonly Counter failures;

    public MetricsRecorder(CollectorRegistry registry, IReadOnlyList<Target> targets)
    {
        var factory = Metrics.WithCustomRegistry(registry);

        up = factory.CreateGauge(MetricNames.TargetUp,
            "1 when the target's last check passed, 0 when it failed.",
            new GaugeConfiguration { LabelNames = [MetricNames.TargetLabel] });

        duration = factory.CreateHistogram(MetricNames.CheckDuration,
            "Response time of each check in seconds, until the status and headers arrived.",
            new HistogramConfiguration { LabelNames = [MetricNames.TargetLabel], Buckets = DurationBuckets });

        failures = factory.CreateCounter(MetricNames.CheckFailures,
            "Failed checks by target and reason.",
            new CounterConfiguration { LabelNames = [MetricNames.TargetLabel, MetricNames.ReasonLabel] });

        // Publish every failure counter at 0 from the start. A counter that only appears at its first failure
        // has no earlier value, so rate() and increase() would miss that first failure.
        foreach (var target in targets)
        {
            foreach (var reason in FailureReasons.All)
            {
                failures.WithLabels(target.Name, reason.ToLabel()).Publish();
            }
        }
    }

    public void Record(CheckResult result)
    {
        up.WithLabels(result.Target).Set(result.Up ? 1 : 0);
        duration.WithLabels(result.Target).Observe(result.Duration.TotalSeconds);

        if (result.Reason is { } reason)
        {
            failures.WithLabels(result.Target, reason.ToLabel()).Inc();
        }
    }
}
