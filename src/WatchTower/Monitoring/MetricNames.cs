namespace WatchTower.Monitoring;

/// <summary>
/// The metric and label names WatchTower publishes. Alert rules and the dashboard depend on these,
/// so a change here is a breaking change.
/// </summary>
public static class MetricNames
{
    /// <summary>Gauge: 1 when the target's last check passed, 0 when it failed.</summary>
    public const string TargetUp = "watchtower_target_up";

    /// <summary>Histogram: response time of each check, in seconds. Its _count is the number of checks.</summary>
    public const string CheckDuration = "watchtower_check_duration_seconds";

    /// <summary>Counter: failed checks, by target and reason.</summary>
    public const string CheckFailures = "watchtower_check_failures_total";

    public const string TargetLabel = "target";
    public const string ReasonLabel = "reason";
}
