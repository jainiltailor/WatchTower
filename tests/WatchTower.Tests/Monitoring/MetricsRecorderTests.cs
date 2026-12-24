using System.Text;
using System.Text.RegularExpressions;
using Prometheus;
using WatchTower.Checks;
using WatchTower.Monitoring;

namespace WatchTower.Tests.Monitoring;

public partial class MetricsRecorderTests
{
    private static readonly Target Api = Target("api");
    private static readonly Target Website = Target("website");

    private static Target Target(string name) =>
        new(name, new Uri("http://localhost/"), HttpMethod.Get, 200, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15));

    private static async Task<string> ExportAsync(CollectorRegistry registry)
    {
        using var stream = new MemoryStream();
        await registry.CollectAndExportAsTextAsync(stream);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    [Fact]
    public async Task Records_up_down_response_time_and_failure_reason()
    {
        var registry = Metrics.NewCustomRegistry();
        var recorder = new MetricsRecorder(registry, [Api, Website]);

        recorder.Record(CheckResult.Success(Api, TimeSpan.FromMilliseconds(120), 200));
        recorder.Record(CheckResult.Failure(Website, TimeSpan.FromSeconds(5), FailureReason.Timeout, "no answer"));

        var text = await ExportAsync(registry);

        Assert.Contains("watchtower_target_up{target=\"api\"} 1", text);
        Assert.Contains("watchtower_target_up{target=\"website\"} 0", text);
        Assert.Contains("watchtower_check_duration_seconds_count{target=\"api\"} 1", text);
        Assert.Contains("watchtower_check_duration_seconds_sum{target=\"api\"} 0.12", text);
        Assert.Contains("watchtower_check_failures_total{target=\"website\",reason=\"timeout\"} 1", text);
    }

    [Fact]
    public async Task Every_failure_counter_starts_at_zero()
    {
        var registry = Metrics.NewCustomRegistry();
        _ = new MetricsRecorder(registry, [Api]);

        var text = await ExportAsync(registry);

        foreach (var reason in FailureReasons.All)
        {
            Assert.Contains($"watchtower_check_failures_total{{target=\"api\",reason=\"{reason.ToLabel()}\"}} 0", text);
        }
    }

    [Fact]
    public async Task Uses_only_the_target_and_reason_labels()
    {
        var registry = Metrics.NewCustomRegistry();
        var recorder = new MetricsRecorder(registry, [Api]);
        recorder.Record(CheckResult.Failure(Api, TimeSpan.FromSeconds(1), FailureReason.WrongStatus, "expected 200, got 500", 500));

        var text = await ExportAsync(registry);
        var labelNames = LabelName().Matches(text).Select(m => m.Groups[1].Value).ToHashSet();

        // "le" is the histogram's bucket label, added by Prometheus itself.
        Assert.Subset(new HashSet<string> { "target", "reason", "le" }, labelNames);
    }

    // Label names inside {...} on watchtower_ lines.
    [GeneratedRegex(@"(?m)^watchtower_\w+\{(?:[^}]*?,)?(\w+)=")]
    private static partial Regex LabelName();
}
