using Microsoft.Extensions.Diagnostics.HealthChecks;
using WatchTower.Checks;

namespace WatchTower.Monitoring;

/// <summary>
/// Liveness, for /healthz: is the scheduler still producing results? If not, WatchTower is stuck and
/// restarting it is the fix, which is exactly what Kubernetes does when a liveness probe fails.
/// It does not depend on the targets being up: a down target is WatchTower working, not failing.
/// </summary>
public sealed class SchedulerHealthCheck(CheckActivity activity, IReadOnlyList<Target> targets, TimeProvider time) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // Allow two full rounds of the slowest target, and never less than 30 seconds.
        var slowest = targets.Max(t => t.Interval + t.Timeout);
        var allowed = TimeSpan.FromTicks(Math.Max(slowest.Ticks * 2, TimeSpan.FromSeconds(30).Ticks));

        var since = time.GetUtcNow() - (activity.LastResultAt ?? activity.StartedAt);
        return Task.FromResult(since <= allowed
            ? HealthCheckResult.Healthy($"last result {since.TotalSeconds:0}s ago")
            : HealthCheckResult.Unhealthy($"no result for {since.TotalSeconds:0}s (allowed {allowed.TotalSeconds:0}s)"));
    }
}

/// <summary>
/// Readiness, for /readyz: has every target been checked at least once? Until then /metrics is incomplete,
/// so Kubernetes keeps WatchTower out of its Service and Prometheus does not see half the picture.
/// </summary>
public sealed class FirstResultsHealthCheck(CheckActivity activity, IReadOnlyList<Target> targets) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var waiting = targets.Where(t => !activity.HasResultFor(t.Name)).Select(t => t.Name).ToList();
        return Task.FromResult(waiting.Count == 0
            ? HealthCheckResult.Healthy($"all {targets.Count} target(s) checked")
            : HealthCheckResult.Unhealthy($"waiting for the first check of: {string.Join(", ", waiting)}"));
    }
}
