namespace WatchTower.Tests;

/// <summary>
/// Finds the repository root from the test's output folder, so tests can check real files such as config/targets.yaml.
/// </summary>
internal static class RepoRoot
{
    public static string Path { get; } = Find();

    private static string Find()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(System.IO.Path.Combine(dir.FullName, "WatchTower.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Could not find WatchTower.slnx above the test folder.");
    }
}
