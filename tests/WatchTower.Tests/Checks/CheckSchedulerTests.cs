using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using WatchTower.Checks;

namespace WatchTower.Tests.Checks;

public class CheckSchedulerTests
{
    internal static Target Every(string name, int intervalMs) =>
        new(name, new Uri("http://localhost/"), HttpMethod.Get, 200, null, TimeSpan.FromMilliseconds(intervalMs), TimeSpan.FromMilliseconds(intervalMs));

    internal static CheckScheduler Scheduler(IReadOnlyList<Target> targets, IChecker checker, params ICheckResultSink[] sinks) =>
        new(targets, checker, sinks, TimeProvider.System, NullLogger<CheckScheduler>.Instance);

    [Fact]
    public async Task A_check_never_overlaps_itself_even_when_slower_than_its_interval()
    {
        // Checks take 300 ms but are due every 50 ms.
        var checker = new FakeChecker(new Dictionary<string, TimeSpan> { ["slow"] = TimeSpan.FromMilliseconds(300) });
        var scheduler = Scheduler([Every("slow", 50)], checker);

        await scheduler.StartAsync(CancellationToken.None);
        await Task.Delay(1000);
        await scheduler.StopAsync(CancellationToken.None);

        Assert.Equal(1, checker.MaxAtOnce("slow"));
        Assert.InRange(checker.Completed("slow"), 2, 4);
    }

    // JK's part: one target that hangs must not stop the others being checked on time.
    [Fact]
    public async Task A_slow_target_does_not_delay_the_others()
    {
        // "slow" takes 5 seconds per check; "fast" answers at once and is due every 100 ms.
        var checker = new FakeChecker(new Dictionary<string, TimeSpan>
        {
            ["slow"] = TimeSpan.FromSeconds(5),
            ["fast"] = TimeSpan.Zero,
        });
        var scheduler = Scheduler([Every("slow", 100), Every("fast", 100)], checker);

        await scheduler.StartAsync(CancellationToken.None);
        await Task.Delay(1000);
        await scheduler.StopAsync(CancellationToken.None);

        // In one second "fast" is due about 10 times. If it waited behind "slow" it would not have finished once.
        Assert.True(checker.Completed("fast") >= 7, $"fast was checked {checker.Completed("fast")} times");
        Assert.Equal(0, checker.Completed("slow"));
    }

    [Fact]
    public async Task Every_result_goes_to_every_sink()
    {
        var checker = new FakeChecker(new Dictionary<string, TimeSpan> { ["api"] = TimeSpan.Zero });
        var first = new RecordingSink();
        var second = new RecordingSink();
        var scheduler = Scheduler([Every("api", 100)], checker, first, second);

        await scheduler.StartAsync(CancellationToken.None);
        await Task.Delay(350);
        await scheduler.StopAsync(CancellationToken.None);

        Assert.NotEmpty(first.Results);
        Assert.Equal(first.Results.Count, second.Results.Count);
        Assert.All(first.Results, r => Assert.Equal("api", r.Target));
    }

    [Fact]
    public async Task Stopping_cancels_a_check_in_progress_and_finishes_quickly()
    {
        var checker = new FakeChecker(new Dictionary<string, TimeSpan> { ["stuck"] = TimeSpan.FromSeconds(30) });
        var scheduler = Scheduler([Every("stuck", 1000)], checker);

        await scheduler.StartAsync(CancellationToken.None);
        await checker.FirstCheckStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var clock = Stopwatch.StartNew();
        await scheduler.StopAsync(CancellationToken.None);

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(2), $"Stopping took {clock.Elapsed}");
        Assert.Equal(1, checker.Cancelled);
        Assert.Equal(0, checker.Completed("stuck"));
    }

    [Fact]
    public async Task A_checker_that_throws_is_reported_as_a_failure_and_checking_goes_on()
    {
        var sink = new RecordingSink();
        var scheduler = Scheduler([Every("buggy", 100)], new ThrowingChecker(), sink);

        await scheduler.StartAsync(CancellationToken.None);
        await Task.Delay(350);
        await scheduler.StopAsync(CancellationToken.None);

        Assert.True(sink.Results.Count >= 2);
        Assert.All(sink.Results, r => Assert.Equal(FailureReason.OtherError, r.Reason));
    }

    internal sealed class RecordingSink : ICheckResultSink
    {
        private readonly List<CheckResult> results = [];

        public IReadOnlyList<CheckResult> Results
        {
            get { lock (results) { return results.ToList(); } }
        }

        public void Record(CheckResult result)
        {
            lock (results) { results.Add(result); }
        }
    }

    private sealed class ThrowingChecker : IChecker
    {
        public Task<CheckResult> CheckAsync(Target target, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("bug");
    }
}
