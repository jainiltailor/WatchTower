using WatchTower;
using WatchTower.Checks;

if (VersionCommand.TryRun(args, Console.Out))
{
    return 0;
}

var app = WatchTowerApp.Build(args);

try
{
    if (OnceCommand.IsRequested(args))
    {
        return await OnceCommand.RunAsync(app.Services, Console.Out);
    }

    // Load the targets now, so a bad file stops WatchTower at startup with a clear message.
    var targets = app.Services.GetRequiredService<IReadOnlyList<Target>>();
    app.Logger.LogInformation("WatchTower {Version} started with {Count} target(s)", VersionCommand.Version, targets.Count);
}
catch (TargetsFileException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

await app.RunAsync();
return 0;
