using Prometheus;
using WatchTower.Checks;
using WatchTower.Monitoring;

namespace WatchTower;

/// <summary>
/// Builds the WatchTower web app. Program.cs runs it; the tests start it on a free port.
/// </summary>
public static class WatchTowerApp
{
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // The targets file path is relative to the folder WatchTower is started from.
        // Change it with --WatchTower:TargetsFile=path or the WatchTower__TargetsFile environment variable.
        var targetsFile = builder.Configuration["WatchTower:TargetsFile"] ?? "config/targets.yaml";
        builder.Services.AddWatchTowerChecks(targetsFile);

        // Each app has its own metrics registry, with the process metrics (memory, CPU, threads) added to it.
        var registry = Metrics.NewCustomRegistry();
        DotNetStats.Register(registry);
        builder.Services.AddSingleton(registry);
        builder.Services.AddSingleton<ICheckResultSink, MetricsRecorder>();

        if (!OnceCommand.IsRequested(args))
        {
            builder.Services.AddCheckScheduler();
        }

        // On Ctrl+C or a stop signal (such as Kubernetes stopping the pod), checks in progress are cancelled
        // and WatchTower exits within this time.
        builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(10));

        // HttpClient logs every request at Information level; checks are logged by WatchTower itself instead.
        builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);

        var app = builder.Build();

        // Prometheus reads the metrics here, in its text format.
        app.MapMetrics("/metrics", registry);

        return app;
    }
}
