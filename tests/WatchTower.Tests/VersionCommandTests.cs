namespace WatchTower.Tests;

public class VersionCommandTests
{
    [Theory]
    [InlineData("--version")]
    [InlineData("-v")]
    public void Prints_the_version_when_asked(string flag)
    {
        var output = new StringWriter();

        var handled = VersionCommand.TryRun([flag], output);

        Assert.True(handled);
        Assert.Equal($"watchtower {VersionCommand.Version}", output.ToString().Trim());
    }

    [Fact]
    public void Does_nothing_without_the_flag()
    {
        var output = new StringWriter();

        var handled = VersionCommand.TryRun(["--urls", "http://localhost:8080"], output);

        Assert.False(handled);
        Assert.Empty(output.ToString());
    }

    [Fact]
    public void Version_matches_the_project_version_without_the_commit()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$", VersionCommand.Version);
    }
}
