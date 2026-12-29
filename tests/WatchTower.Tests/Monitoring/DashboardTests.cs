using System.Text.Json;
using System.Text.RegularExpressions;
using WatchTower.Monitoring;

namespace WatchTower.Tests.Monitoring;

/// <summary>
/// Checks the Grafana dashboard in k8s/watchtower/dashboards against the metrics WatchTower really publishes,
/// so renaming a metric cannot silently leave the dashboard empty.
/// </summary>
public partial class DashboardTests
{
    private static readonly JsonElement Dashboard = JsonDocument.Parse(
        File.ReadAllText(Path.Combine(RepoRoot.Path, "k8s", "watchtower", "dashboards", "watchtower.json"))).RootElement;

    private static IEnumerable<JsonElement> Panels => Dashboard.GetProperty("panels").EnumerateArray();

    private static IEnumerable<string> Queries => Panels
        .SelectMany(p => p.GetProperty("targets").EnumerateArray())
        .Select(t => t.GetProperty("expr").GetString()!);

    [Fact]
    public void Every_panel_has_a_unique_id_and_a_title()
    {
        var ids = Panels.Select(p => p.GetProperty("id").GetInt32()).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(Panels, p => Assert.False(string.IsNullOrWhiteSpace(p.GetProperty("title").GetString())));
    }

    [Fact]
    public void Every_query_uses_only_metrics_watchtower_publishes()
    {
        var known = new HashSet<string>
        {
            MetricNames.TargetUp,
            MetricNames.CheckDuration + "_bucket",
            MetricNames.CheckFailures,
            "ALERTS",
        };

        foreach (var query in Queries)
        {
            var used = MetricName().Matches(query).Select(m => m.Value).ToList();
            Assert.NotEmpty(used);
            Assert.All(used, name => Assert.Contains(name, known));
        }
    }

    [Fact]
    public void Every_panel_reads_from_the_prometheus_data_source()
    {
        Assert.All(Panels, p => Assert.Equal("prometheus", p.GetProperty("datasource").GetProperty("uid").GetString()));
    }

    [Fact]
    public void Target_queries_follow_the_target_picker()
    {
        Assert.All(Queries.Where(q => q.Contains("watchtower_")), q => Assert.Contains("target=~\"$target\"", q));
    }

    // Metric names: watchtower_* or ALERTS, followed by a label list or a space.
    [GeneratedRegex(@"\b(watchtower_[a-z_]+|ALERTS)\b")]
    private static partial Regex MetricName();
}
