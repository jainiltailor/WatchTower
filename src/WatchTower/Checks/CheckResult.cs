namespace WatchTower.Checks;

/// <summary>
/// The outcome of one check of one target.
/// </summary>
/// <param name="Target">The target's name.</param>
/// <param name="Up">True when the target answered as expected.</param>
/// <param name="Duration">The response time: from sending the request until the status and headers arrived.
/// For a timeout this is how long WatchTower waited.</param>
/// <param name="Reason">Why the check failed, or null when it is up.</param>
/// <param name="StatusCode">The status code received, or null when no response arrived.</param>
/// <param name="Detail">A short explanation for logs, such as "expected 200, got 503".</param>
public sealed record CheckResult(
    string Target,
    bool Up,
    TimeSpan Duration,
    FailureReason? Reason,
    int? StatusCode,
    string? Detail)
{
    public static CheckResult Success(Target target, TimeSpan duration, int statusCode) =>
        new(target.Name, true, duration, null, statusCode, null);

    public static CheckResult Failure(Target target, TimeSpan duration, FailureReason reason, string detail, int? statusCode = null) =>
        new(target.Name, false, duration, reason, statusCode, detail);
}
