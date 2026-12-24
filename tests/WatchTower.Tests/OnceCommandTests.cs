using Microsoft.Extensions.DependencyInjection;
using WatchTower.Checks;

namespace WatchTower.Tests;

public class OnceCommandTests
{
    [Fact]
    public async Task Prints_each_target_and_fails_when_one_is_down()
    {
        await using var website = await TestWebsite.StartAsync();
        var yaml = $"""
            targets:
              - name: good
                url: {website.Url("/ok")}
              - name: broken
                url: {website.Url("/status/500")}
            """;
        var file = Path.GetTempFileName();
        await File.WriteAllTextAsync(file, yaml);

        try
        {
            var services = new ServiceCollection().AddWatchTowerChecks(file).BuildServiceProvider();
            var output = new StringWriter();

            var exitCode = await OnceCommand.RunAsync(services, output);

            Assert.Equal(1, exitCode);
            var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
            Assert.StartsWith("UP    good", lines[0]);
            Assert.StartsWith("DOWN  broken", lines[1]);
            Assert.Contains("wrong_status: expected 200, got 500", lines[1]);
        }
        finally
        {
            File.Delete(file);
        }
    }
}
