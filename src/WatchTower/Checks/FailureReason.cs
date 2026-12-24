namespace WatchTower.Checks;

/// <summary>
/// Why a check failed. Each reason becomes the "reason" label on the failure counter, so the list must stay
/// short and fixed: Prometheus keeps one time series per target and reason.
/// </summary>
public enum FailureReason
{
    WrongStatus,
    MissingText,
    Timeout,
    ConnectionRefused,
    DnsFailure,
    TlsError,
    OtherError,
}

public static class FailureReasons
{
    public static IReadOnlyList<FailureReason> All { get; } = Enum.GetValues<FailureReason>();

    /// <summary>The value used in metrics and logs, such as "wrong_status".</summary>
    public static string ToLabel(this FailureReason reason) => reason switch
    {
        FailureReason.WrongStatus => "wrong_status",
        FailureReason.MissingText => "missing_text",
        FailureReason.Timeout => "timeout",
        FailureReason.ConnectionRefused => "connection_refused",
        FailureReason.DnsFailure => "dns_failure",
        FailureReason.TlsError => "tls_error",
        FailureReason.OtherError => "other_error",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Every failure reason needs a label."),
    };
}
