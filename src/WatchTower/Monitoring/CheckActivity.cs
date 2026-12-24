using System.Collections.Concurrent;
using WatchTower.Checks;

namespace WatchTower.Monitoring;

/// <summary>
/// Remembers when results last arrived, so WatchTower can report on its own health.
/// </summary>
public sealed class CheckActivity(TimeProvider time) : ICheckResultSink
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> lastResult = new();

    public DateTimeOffset StartedAt { get; } = time.GetUtcNow();

    public void Record(CheckResult result) => lastResult[result.Target] = time.GetUtcNow();

    /// <summary>When any result last arrived, or null before the first one.</summary>
    public DateTimeOffset? LastResultAt => lastResult.IsEmpty ? null : lastResult.Values.Max();

    public bool HasResultFor(string target) => lastResult.ContainsKey(target);
}
