namespace WatchTower.Checks;

/// <summary>
/// Receives every check result. The scheduler hands each result to all registered sinks:
/// the log now, and Prometheus metrics from Task 4.
/// </summary>
public interface ICheckResultSink
{
    void Record(CheckResult result);
}
