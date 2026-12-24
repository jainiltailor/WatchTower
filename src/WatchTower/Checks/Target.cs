namespace WatchTower.Checks;

/// <summary>
/// One website or API to check, as read from the targets file.
/// </summary>
/// <param name="Name">Short name used in metrics and alerts, such as "supplygrid-health".</param>
/// <param name="Url">The address to call.</param>
/// <param name="Method">GET or HEAD.</param>
/// <param name="ExpectedStatus">The status code that counts as up.</param>
/// <param name="MustContain">Text the response body must contain to count as up, or null for no body check.</param>
/// <param name="Timeout">How long to wait before the check counts as a timeout.</param>
/// <param name="Interval">How often to check.</param>
public sealed record Target(
    string Name,
    Uri Url,
    HttpMethod Method,
    int ExpectedStatus,
    string? MustContain,
    TimeSpan Timeout,
    TimeSpan Interval);
