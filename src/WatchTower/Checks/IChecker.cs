namespace WatchTower.Checks;

public interface IChecker
{
    /// <summary>
    /// Checks one target once. Never throws for a failing target: failures come back as a result.
    /// Throws <see cref="OperationCanceledException"/> only when <paramref name="cancellationToken"/> is cancelled,
    /// which means WatchTower is stopping.
    /// </summary>
    Task<CheckResult> CheckAsync(Target target, CancellationToken cancellationToken);
}
