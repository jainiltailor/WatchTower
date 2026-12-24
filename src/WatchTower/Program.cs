using WatchTower;

if (VersionCommand.TryRun(args, Console.Out))
{
    return;
}

// The web host will serve /metrics and /healthz (Task 4) and run the checks in the background (Task 3).
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Logger.LogInformation("WatchTower {Version} started", VersionCommand.Version);
app.Run();
