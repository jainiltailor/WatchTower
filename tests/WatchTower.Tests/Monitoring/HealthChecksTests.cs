using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using WatchTower.Checks;
using WatchTower.Monitoring;

namespace WatchTower.Tests.Monitoring;

public class HealthChecksTests
{
    private static readonly Target Api =
        new("api", new Uri("http://localhost/"), HttpMethod.Get, 200, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15));

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class ManualClock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task Live_while_results_keep_arriving_and_not_once_they_stop()
    {
        var clock = new ManualClock(DateTimeOffset.UnixEpoch);
        var activity = new CheckActivity(clock);
        var check = new SchedulerHealthCheck(activity, [Api], clock);

        // Slowest round is 15s + 5s, so two rounds are allowed: 40 seconds.
        clock.Now += TimeSpan.FromSeconds(10);
        activity.Record(CheckResult.Success(Api, TimeSpan.FromMilliseconds(5), 200));
        clock.Now += TimeSpan.FromSeconds(39);
        Assert.Equal(HealthStatus.Healthy, (await check.CheckHealthAsync(new())).Status);

        clock.Now += TimeSpan.FromSeconds(2);
        Assert.Equal(HealthStatus.Unhealthy, (await check.CheckHealthAsync(new())).Status);
    }

    [Fact]
    public async Task A_down_target_still_counts_as_watchtower_being_alive()
    {
        var clock = new ManualClock(DateTimeOffset.UnixEpoch);
        var activity = new CheckActivity(clock);
        activity.Record(CheckResult.Failure(Api, TimeSpan.FromSeconds(5), FailureReason.Timeout, "no answer"));

        var result = await new SchedulerHealthCheck(activity, [Api], clock).CheckHealthAsync(new());

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public async Task Ready_only_after_every_target_was_checked_once()
    {
        var other = Api with { Name = "other" };
        var activity = new CheckActivity(TimeProvider.System);
        var check = new FirstResultsHealthCheck(activity, [Api, other]);

        activity.Record(CheckResult.Success(Api, TimeSpan.Zero, 200));
        var waiting = await check.CheckHealthAsync(new());
        Assert.Equal(HealthStatus.Unhealthy, waiting.Status);
        Assert.Contains("other", waiting.Description);

        activity.Record(CheckResult.Success(other, TimeSpan.Zero, 200));
        Assert.Equal(HealthStatus.Healthy, (await check.CheckHealthAsync(new())).Status);
    }

    [Fact]
    public async Task Healthz_and_readyz_answer_on_the_running_app()
    {
        await using var website = await TestWebsite.StartAsync();
        await using var app = await RunningApp.StartAsync($"""
            targets:
              - name: down
                url: {website.Url("/status/503")}
                interval: 1s
                timeout: 1s
            """);

        await app.WaitForMetricsAsync(t => t.Contains("watchtower_target_up{target=\"down\"}"));

        var live = await app.Client.GetAsync("/healthz");
        var ready = await app.Client.GetAsync("/readyz");

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Contains("\"status\":\"Healthy\"", await ready.Content.ReadAsStringAsync());
    }
}
