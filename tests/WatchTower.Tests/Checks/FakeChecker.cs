using System.Collections.Concurrent;
using WatchTower.Checks;

namespace WatchTower.Tests.Checks;

/// <summary>
/// A checker whose checks take a set time per target, and which counts checks and how many run at once.
/// </summary>
internal sealed class FakeChecker(IReadOnlyDictionary<string, TimeSpan> delays) : IChecker
{
    private readonly ConcurrentDictionary<string, int> running = new();
    private readonly ConcurrentDictionary<string, int> maxRunning = new();
    private readonly ConcurrentDictionary<string, int> completed = new();
    private int cancelled;

    public int Completed(string target) => completed.GetValueOrDefault(target);

    public int MaxAtOnce(string target) => maxRunning.GetValueOrDefault(target);

    public int Cancelled => cancelled;

    public TaskCompletionSource FirstCheckStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<CheckResult> CheckAsync(Target target, CancellationToken cancellationToken)
    {
        var now = running.AddOrUpdate(target.Name, 1, (_, n) => n + 1);
        maxRunning.AddOrUpdate(target.Name, now, (_, max) => Math.Max(max, now));
        FirstCheckStarted.TrySetResult();
        try
        {
            await Task.Delay(delays[target.Name], cancellationToken);
            completed.AddOrUpdate(target.Name, 1, (_, n) => n + 1);
            return CheckResult.Success(target, delays[target.Name], 200);
        }
        catch (OperationCanceledException)
        {
            Interlocked.Increment(ref cancelled);
            throw;
        }
        finally
        {
            running.AddOrUpdate(target.Name, 0, (_, n) => n - 1);
        }
    }
}
