namespace WatchTower.Checks;

/// <summary>
/// Logs each result: a failure as a warning, so it stands out, and a success at debug level, to keep the log quiet.
/// </summary>
public sealed class LoggingResultSink(ILogger<LoggingResultSink> logger) : ICheckResultSink
{
    public void Record(CheckResult result)
    {
        if (result.Up)
        {
            logger.LogDebug("{Target} is up: {Status} in {Ms:0} ms", result.Target, result.StatusCode, result.Duration.TotalMilliseconds);
        }
        else
        {
            logger.LogWarning("{Target} is down ({Reason}): {Detail}", result.Target, result.Reason?.ToLabel(), result.Detail);
        }
    }
}
