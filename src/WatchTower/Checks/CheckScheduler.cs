namespace WatchTower.Checks;

/// <summary>
/// Checks every target on its own interval, all at the same time, until WatchTower stops.
/// </summary>
/// <remarks>
/// Each target has its own loop, so a slow target only delays itself. Inside a loop the next check starts
/// only after the last one finished, so a check never overlaps itself: if a check takes longer than the
/// interval, the next one starts straight after it instead of piling up.
/// </remarks>
public sealed class CheckScheduler(
    IReadOnlyList<Target> targets,
    IChecker checker,
    IEnumerable<ICheckResultSink> sinks,
    TimeProvider time,
    ILogger<CheckScheduler> logger) : BackgroundService
{
    private readonly ICheckResultSink[] sinks = sinks.ToArray();

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Checking {Count} target(s): {Names}", targets.Count, string.Join(", ", targets.Select(t => t.Name)));
        return Task.WhenAll(targets.Select(t => RunTargetAsync(t, stoppingToken)));
    }

    private async Task RunTargetAsync(Target target, CancellationToken stoppingToken)
    {
        // Leave the startup path before the first check, so one target never holds up starting the others.
        await Task.Yield();

        using var timer = new PeriodicTimer(target.Interval, time);
        try
        {
            do
            {
                await CheckOnceAsync(target, stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // WatchTower is stopping: the check in progress was cancelled and the loop ends quietly.
        }
    }

    private async Task CheckOnceAsync(Target target, CancellationToken stoppingToken)
    {
        CheckResult result;
        try
        {
            result = await checker.CheckAsync(target, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A bug in a checker must not end this target's loop: report it as a failed check and carry on.
            logger.LogError(ex, "Checking {Target} failed unexpectedly", target.Name);
            result = CheckResult.Failure(target, TimeSpan.Zero, FailureReason.OtherError, ex.Message);
        }

        foreach (var sink in sinks)
        {
            sink.Record(result);
        }
    }
}
