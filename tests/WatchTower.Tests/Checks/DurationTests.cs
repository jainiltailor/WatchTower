using WatchTower.Checks;

namespace WatchTower.Tests.Checks;

public class DurationTests
{
    [Theory]
    [InlineData("500ms", 500)]
    [InlineData("15s", 15_000)]
    [InlineData("1.5s", 1_500)]
    [InlineData("2m", 120_000)]
    [InlineData("1h", 3_600_000)]
    public void Reads_prometheus_style_durations(string text, int expectedMs)
    {
        Assert.True(Duration.TryParse(text, out var value));
        Assert.Equal(TimeSpan.FromMilliseconds(expectedMs), value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("15")]
    [InlineData("fast")]
    [InlineData("-5s")]
    [InlineData("0s")]
    [InlineData("1d")]
    public void Rejects_anything_else(string text)
    {
        Assert.False(Duration.TryParse(text, out _));
    }
}
