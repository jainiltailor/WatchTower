using WatchTower.Checks;

namespace WatchTower.Tests.Checks;

public class TargetsFileTests
{
    [Fact]
    public void Reads_targets_and_fills_in_defaults()
    {
        var targets = TargetsFile.Parse("""
            defaults:
              interval: 30s
              timeout: 2s
            targets:
              - name: shop-health
                url: http://localhost:8080/health
              - name: website
                url: https://example.com/
                method: head
                expectedStatus: 204
                interval: 1m
                timeout: 10s
            """);

        Assert.Equal(2, targets.Count);

        var health = targets[0];
        Assert.Equal("shop-health", health.Name);
        Assert.Equal(new Uri("http://localhost:8080/health"), health.Url);
        Assert.Equal(HttpMethod.Get, health.Method);
        Assert.Equal(200, health.ExpectedStatus);
        Assert.Null(health.MustContain);
        Assert.Equal(TimeSpan.FromSeconds(30), health.Interval);
        Assert.Equal(TimeSpan.FromSeconds(2), health.Timeout);

        var website = targets[1];
        Assert.Equal(HttpMethod.Head, website.Method);
        Assert.Equal(204, website.ExpectedStatus);
        Assert.Equal(TimeSpan.FromMinutes(1), website.Interval);
        Assert.Equal(TimeSpan.FromSeconds(10), website.Timeout);
    }

    [Fact]
    public void Uses_built_in_defaults_when_the_file_has_none()
    {
        var target = Assert.Single(TargetsFile.Parse("""
            targets:
              - name: api
                url: http://localhost/
            """));

        Assert.Equal(TargetsFile.DefaultInterval, target.Interval);
        Assert.Equal(TargetsFile.DefaultTimeout, target.Timeout);
    }

    [Fact]
    public void Reports_every_problem_at_once()
    {
        var error = Assert.Throws<TargetsFileException>(() => TargetsFile.Parse("""
            targets:
              - name: Bad Name
                url: not-a-url
              - name: twice
                url: ftp://example.com/
                method: POST
              - name: twice
                url: http://localhost/
                expectedStatus: 700
                interval: 10s
                timeout: 20s
              - url: http://localhost/
                interval: soon
            """));

        Assert.Contains("target 'Bad Name': 'name' must be lowercase", error.Message);
        Assert.Contains("target 'Bad Name': 'url' must be a full http:// or https:// address", error.Message);
        Assert.Contains("target 'twice': 'url' must be a full", error.Message);
        Assert.Contains("target 'twice': 'method' must be GET or HEAD", error.Message);
        Assert.Contains("target 'twice': the name is used more than once", error.Message);
        Assert.Contains("'expectedStatus' must be between 100 and 599", error.Message);
        Assert.Contains("'timeout' must not be longer than 'interval'", error.Message);
        Assert.Contains("target 4: 'name' is required", error.Message);
        Assert.Contains("'soon' is not a duration", error.Message);
    }

    [Fact]
    public void Rejects_a_body_check_on_head_requests()
    {
        var error = Assert.Throws<TargetsFileException>(() => TargetsFile.Parse("""
            targets:
              - name: api
                url: http://localhost/
                method: HEAD
                mustContain: ok
            """));

        Assert.Contains("cannot be used with HEAD", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("targets: []")]
    [InlineData("defaults:\n  interval: 5s")]
    public void Rejects_a_file_without_targets(string yaml)
    {
        var error = Assert.Throws<TargetsFileException>(() => TargetsFile.Parse(yaml));
        Assert.Contains("has no targets", error.Message);
    }

    [Fact]
    public void Reports_broken_yaml_with_its_line()
    {
        var error = Assert.Throws<TargetsFileException>(() => TargetsFile.Parse("targets:\n  - name: [unclosed\n"));
        Assert.Contains("is not valid YAML", error.Message);
    }

    [Fact]
    public void Says_which_file_is_missing()
    {
        var error = Assert.Throws<TargetsFileException>(() => TargetsFile.Load("no-such-file.yaml"));
        Assert.Contains("'no-such-file.yaml' was not found", error.Message);
    }

    [Fact]
    public void The_sample_config_file_is_valid()
    {
        var targets = TargetsFile.Load(Path.Combine(RepoRoot.Path, "config", "targets.yaml"));
        Assert.Contains(targets, t => t.Name == "supplygrid-health");
    }

    [Fact]
    public void The_kubernetes_config_file_is_valid()
    {
        var targets = TargetsFile.Load(Path.Combine(RepoRoot.Path, "k8s", "watchtower", "targets.yaml"));
        Assert.All(targets, t => Assert.True(t.Url.Host.EndsWith(".svc.cluster.local") || t.Url.Scheme == "https", t.Name));
    }
}
