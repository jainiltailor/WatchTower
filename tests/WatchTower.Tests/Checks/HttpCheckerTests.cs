using Microsoft.Extensions.DependencyInjection;
using WatchTower.Checks;

namespace WatchTower.Tests.Checks;

public sealed class HttpCheckerTests : IAsyncLifetime
{
    private TestWebsite website = null!;
    private readonly IChecker checker = new ServiceCollection()
        .AddWatchTowerChecks("not-used.yaml")
        .BuildServiceProvider()
        .GetRequiredService<IChecker>();

    public async Task InitializeAsync() => website = await TestWebsite.StartAsync();

    public async Task DisposeAsync() => await website.DisposeAsync();

    internal static Target TargetFor(Uri url, int expectedStatus = 200, string? mustContain = null, int timeoutMs = 2000) =>
        new("test", url, HttpMethod.Get, expectedStatus, mustContain, TimeSpan.FromMilliseconds(timeoutMs), TimeSpan.FromSeconds(15));

    [Fact]
    public async Task A_page_with_the_expected_status_is_up()
    {
        var result = await checker.CheckAsync(TargetFor(website.Url("/ok")), CancellationToken.None);

        Assert.True(result.Up);
        Assert.Equal(200, result.StatusCode);
        Assert.Null(result.Reason);
        Assert.InRange(result.Duration, TimeSpan.Zero, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task A_different_status_is_down_with_the_status_it_got()
    {
        var result = await checker.CheckAsync(TargetFor(website.Url("/status/503")), CancellationToken.None);

        Assert.False(result.Up);
        Assert.Equal(FailureReason.WrongStatus, result.Reason);
        Assert.Equal(503, result.StatusCode);
        Assert.Equal("expected 200, got 503", result.Detail);
    }

    [Fact]
    public async Task The_expected_status_can_be_something_other_than_200()
    {
        var result = await checker.CheckAsync(TargetFor(website.Url("/status/204"), expectedStatus: 204), CancellationToken.None);

        Assert.True(result.Up);
    }

    [Fact]
    public async Task A_page_containing_the_required_text_is_up()
    {
        var result = await checker.CheckAsync(TargetFor(website.Url("/ok"), mustContain: "Healthy"), CancellationToken.None);

        Assert.True(result.Up);
    }

    [Fact]
    public async Task A_page_without_the_required_text_is_down_even_with_a_200()
    {
        var result = await checker.CheckAsync(TargetFor(website.Url("/text/Unhealthy"), mustContain: "Healthy"), CancellationToken.None);

        Assert.False(result.Up);
        Assert.Equal(FailureReason.MissingText, result.Reason);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal("response did not contain 'Healthy'", result.Detail);
    }

    [Fact]
    public async Task A_page_slower_than_the_timeout_is_a_timeout()
    {
        var result = await checker.CheckAsync(TargetFor(website.Url("/slow/5000"), timeoutMs: 200), CancellationToken.None);

        Assert.False(result.Up);
        Assert.Equal(FailureReason.Timeout, result.Reason);
        Assert.Null(result.StatusCode);
        // It gave up at the timeout instead of waiting the full 5 seconds.
        Assert.InRange(result.Duration, TimeSpan.FromMilliseconds(150), TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Nothing_listening_is_connection_refused()
    {
        // Windows retries a refused local connection for about 2 seconds before giving up; Linux refuses at once.
        var result = await checker.CheckAsync(TargetFor(TestWebsite.ClosedPortUrl(), timeoutMs: 5000), CancellationToken.None);

        Assert.False(result.Up);
        Assert.Equal(FailureReason.ConnectionRefused, result.Reason);
    }

    [Fact]
    public async Task Stopping_watchtower_cancels_the_check_instead_of_reporting_a_timeout()
    {
        using var stopping = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => checker.CheckAsync(TargetFor(website.Url("/slow/5000")), stopping.Token));
    }

    [Fact]
    public void Every_failure_reason_has_its_own_label()
    {
        var labels = FailureReasons.All.Select(r => r.ToLabel()).ToList();

        Assert.Equal(labels.Count, labels.Distinct().Count());
        Assert.All(labels, l => Assert.Matches("^[a-z_]+$", l));
    }
}
