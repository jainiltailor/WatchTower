using WatchTower.Checks;

namespace WatchTower;

/// <summary>
/// "watchtower --once": checks every target one time, prints the results and exits.
/// The exit code is 0 when every target is up and 1 otherwise, so scripts can use it.
/// </summary>
public static class OnceCommand
{
    public static bool IsRequested(string[] args) => args.Contains("--once");

    public static async Task<int> RunAsync(IServiceProvider services, TextWriter output, CancellationToken cancellationToken = default)
    {
        var targets = services.GetRequiredService<IReadOnlyList<Target>>();
        var checker = services.GetRequiredService<IChecker>();

        var results = await Task.WhenAll(targets.Select(t => checker.CheckAsync(t, cancellationToken)));

        var width = targets.Max(t => t.Name.Length);
        foreach (var result in results)
        {
            var state = result.Up ? "UP  " : "DOWN";
            var status = result.StatusCode?.ToString() ?? "---";
            var why = result.Up ? "" : $"  {result.Reason!.Value.ToLabel()}: {result.Detail}";
            output.WriteLine($"{state}  {result.Target.PadRight(width)}  {result.Duration.TotalMilliseconds,6:0} ms  {status}{why}");
        }

        return results.All(r => r.Up) ? 0 : 1;
    }
}
