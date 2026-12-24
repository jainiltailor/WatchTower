using System.Reflection;

namespace WatchTower;

public static class VersionCommand
{
    /// <summary>
    /// The version from Directory.Build.props, without the "+commit" part the build adds.
    /// </summary>
    public static string Version { get; } = ReadVersion();

    /// <summary>
    /// Writes the version and returns true when the arguments ask for it, so the app can stop there.
    /// </summary>
    public static bool TryRun(string[] args, TextWriter output)
    {
        if (!args.Any(a => a is "--version" or "-v"))
        {
            return false;
        }

        output.WriteLine($"watchtower {Version}");
        return true;
    }

    private static string ReadVersion()
    {
        var informational = typeof(VersionCommand).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "unknown";

        var plus = informational.IndexOf('+');
        return plus < 0 ? informational : informational[..plus];
    }
}
