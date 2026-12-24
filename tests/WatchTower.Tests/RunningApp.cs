using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;

namespace WatchTower.Tests;

/// <summary>
/// The real WatchTower app, started on a free local port with a targets file written for the test.
/// </summary>
public sealed class RunningApp : IAsyncDisposable
{
    private readonly WebApplication app;
    private readonly string targetsFile;

    private RunningApp(WebApplication app, string targetsFile, Uri baseAddress)
    {
        this.app = app;
        this.targetsFile = targetsFile;
        Client = new HttpClient { BaseAddress = baseAddress };
    }

    public HttpClient Client { get; }

    public static async Task<RunningApp> StartAsync(string targetsYaml)
    {
        var file = Path.GetTempFileName();
        await File.WriteAllTextAsync(file, targetsYaml);

        var app = WatchTowerApp.Build([$"--WatchTower:TargetsFile={file}", "--urls=http://127.0.0.1:0", "--Logging:LogLevel:Default=Warning"]);
        await app.StartAsync();

        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        return new RunningApp(app, file, new Uri(address));
    }

    /// <summary>Reads /metrics until <paramref name="ready"/> is true for its text, or fails after a few seconds.</summary>
    public async Task<string> WaitForMetricsAsync(Func<string, bool> ready)
    {
        var text = "";
        for (var i = 0; i < 50; i++)
        {
            text = await Client.GetStringAsync("/metrics");
            if (ready(text))
            {
                return text;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"/metrics never matched. Last text:{Environment.NewLine}{text}");
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await app.StopAsync();
        await app.DisposeAsync();
        File.Delete(targetsFile);
    }
}
