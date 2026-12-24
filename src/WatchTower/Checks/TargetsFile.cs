using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace WatchTower.Checks;

/// <summary>
/// Loads the targets to check from a YAML file. Every problem in the file is reported at once,
/// so a bad config fails at startup with a clear message instead of failing checks later.
/// </summary>
public static partial class TargetsFile
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(15);
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan MinimumInterval = TimeSpan.FromSeconds(1);

    public static IReadOnlyList<Target> Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new TargetsFileException($"The targets file '{path}' was not found.");
        }

        return Parse(File.ReadAllText(path), path);
    }

    public static IReadOnlyList<Target> Parse(string yaml, string source = "targets file")
    {
        FileModel? file;
        try
        {
            file = new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build()
                .Deserialize<FileModel?>(yaml);
        }
        catch (YamlException ex)
        {
            throw new TargetsFileException($"{source} is not valid YAML (line {ex.Start.Line}): {ex.InnerException?.Message ?? ex.Message}");
        }

        var errors = new List<string>();
        var targets = new List<Target>();

        if (file?.Targets is not { Count: > 0 })
        {
            throw new TargetsFileException($"{source} has no targets. Add at least one under 'targets:'.");
        }

        var defaultInterval = ReadDuration(file.Defaults?.Interval, DefaultInterval, "defaults.interval", errors);
        var defaultTimeout = ReadDuration(file.Defaults?.Timeout, DefaultTimeout, "defaults.timeout", errors);

        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < file.Targets.Count; i++)
        {
            var model = file.Targets[i];
            var where = string.IsNullOrWhiteSpace(model.Name) ? $"target {i + 1}" : $"target '{model.Name}'";
            var errorCount = errors.Count;

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                errors.Add($"{where}: 'name' is required.");
            }
            else if (!NamePattern().IsMatch(model.Name))
            {
                errors.Add($"{where}: 'name' must be lowercase letters, digits and dashes, starting with a letter or digit.");
            }
            else if (!names.Add(model.Name))
            {
                errors.Add($"{where}: the name is used more than once.");
            }

            Uri? url = null;
            if (string.IsNullOrWhiteSpace(model.Url))
            {
                errors.Add($"{where}: 'url' is required.");
            }
            else if (!Uri.TryCreate(model.Url, UriKind.Absolute, out url) || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
            {
                errors.Add($"{where}: 'url' must be a full http:// or https:// address.");
            }

            var methodText = (model.Method ?? "GET").ToUpperInvariant();
            if (methodText is not ("GET" or "HEAD"))
            {
                errors.Add($"{where}: 'method' must be GET or HEAD.");
            }

            var status = model.ExpectedStatus ?? 200;
            if (status is < 100 or > 599)
            {
                errors.Add($"{where}: 'expectedStatus' must be between 100 and 599.");
            }

            if (model.MustContain is not null && methodText == "HEAD")
            {
                errors.Add($"{where}: 'mustContain' needs a body, so it cannot be used with HEAD.");
            }

            var interval = ReadDuration(model.Interval, defaultInterval, $"{where}: 'interval'", errors);
            var timeout = ReadDuration(model.Timeout, defaultTimeout, $"{where}: 'timeout'", errors);

            if (interval < MinimumInterval)
            {
                errors.Add($"{where}: 'interval' must be at least 1s.");
            }

            if (timeout > interval)
            {
                errors.Add($"{where}: 'timeout' must not be longer than 'interval'.");
            }

            if (errors.Count == errorCount)
            {
                targets.Add(new Target(model.Name!, url!, new HttpMethod(methodText), status, model.MustContain, timeout, interval));
            }
        }

        if (errors.Count > 0)
        {
            throw new TargetsFileException($"{source} has {errors.Count} problem(s):{Environment.NewLine}  - {string.Join($"{Environment.NewLine}  - ", errors)}");
        }

        return targets;
    }

    private static TimeSpan ReadDuration(string? text, TimeSpan fallback, string field, List<string> errors)
    {
        if (text is null)
        {
            return fallback;
        }

        if (Duration.TryParse(text, out var value))
        {
            return value;
        }

        errors.Add($"{field} '{text}' is not a duration. Use a number and a unit, such as 500ms, 15s or 1m.");
        return fallback;
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]*$")]
    private static partial Regex NamePattern();

    private sealed class FileModel
    {
        public DefaultsModel? Defaults { get; set; }
        public List<TargetModel>? Targets { get; set; }
    }

    private sealed class DefaultsModel
    {
        public string? Interval { get; set; }
        public string? Timeout { get; set; }
    }

    private sealed class TargetModel
    {
        public string? Name { get; set; }
        public string? Url { get; set; }
        public string? Method { get; set; }
        public int? ExpectedStatus { get; set; }
        public string? MustContain { get; set; }
        public string? Interval { get; set; }
        public string? Timeout { get; set; }
    }
}

public sealed class TargetsFileException(string message) : Exception(message);
