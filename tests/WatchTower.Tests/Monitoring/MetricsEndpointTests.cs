namespace WatchTower.Tests.Monitoring;

public class MetricsEndpointTests
{
    [Fact]
    public async Task Metrics_endpoint_shows_check_results_and_process_metrics()
    {
        await using var website = await TestWebsite.StartAsync();
        await using var app = await RunningApp.StartAsync($"""
            targets:
              - name: good
                url: {website.Url("/ok")}
                interval: 1s
                timeout: 1s
              - name: broken
                url: {website.Url("/status/500")}
                interval: 1s
                timeout: 1s
            """);

        var text = await app.WaitForMetricsAsync(t => t.Contains("watchtower_target_up{target=\"broken\"}"));

        Assert.Contains("watchtower_target_up{target=\"good\"} 1", text);
        Assert.Contains("watchtower_target_up{target=\"broken\"} 0", text);
        Assert.Contains("watchtower_check_failures_total{target=\"broken\",reason=\"wrong_status\"}", text);
        Assert.Contains("process_working_set_bytes", text);
    }
}
