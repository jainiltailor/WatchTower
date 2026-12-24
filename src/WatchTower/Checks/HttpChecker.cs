using System.Net.Sockets;

namespace WatchTower.Checks;

/// <summary>
/// Checks a target with one HTTP request and turns whatever happens into a <see cref="CheckResult"/>.
/// </summary>
public sealed class HttpChecker(IHttpClientFactory httpClientFactory, TimeProvider time) : IChecker
{
    public const string HttpClientName = "checks";

    public async Task<CheckResult> CheckAsync(Target target, CancellationToken cancellationToken)
    {
        // Every check has its own timeout. Without one, a target that accepts the connection but never
        // answers would hold the check forever, and WatchTower would stop reporting on it.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(target.Timeout);

        var client = httpClientFactory.CreateClient(HttpClientName);
        var started = time.GetTimestamp();

        try
        {
            using var request = new HttpRequestMessage(target.Method, target.Url);

            // ResponseHeadersRead: stop the clock when the status arrives, not after downloading the whole body.
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            var elapsed = time.GetElapsedTime(started);
            var status = (int)response.StatusCode;

            if (status != target.ExpectedStatus)
            {
                return CheckResult.Failure(target, elapsed, FailureReason.WrongStatus, $"expected {target.ExpectedStatus}, got {status}", status);
            }

            // JK's part: a 200 is not proof of health. An error page or an empty shell can still return 200,
            // so a target can also require text that only a working response contains.
            if (target.MustContain is not null)
            {
                var body = await response.Content.ReadAsStringAsync(timeout.Token);
                if (!body.Contains(target.MustContain, StringComparison.Ordinal))
                {
                    return CheckResult.Failure(target, elapsed, FailureReason.MissingText, $"response did not contain '{target.MustContain}'", status);
                }
            }

            return CheckResult.Success(target, elapsed, status);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Our own timeout fired, not a shutdown.
            return CheckResult.Failure(target, time.GetElapsedTime(started), FailureReason.Timeout, $"no answer within {target.Timeout.TotalMilliseconds:0} ms");
        }
        catch (HttpRequestException ex)
        {
            return CheckResult.Failure(target, time.GetElapsedTime(started), Classify(ex), ex.Message);
        }
    }

    private static FailureReason Classify(HttpRequestException ex) => ex.HttpRequestError switch
    {
        HttpRequestError.NameResolutionError => FailureReason.DnsFailure,
        HttpRequestError.SecureConnectionError => FailureReason.TlsError,
        HttpRequestError.ConnectionError when ex.InnerException is SocketException { SocketErrorCode: SocketError.ConnectionRefused }
            => FailureReason.ConnectionRefused,
        _ => FailureReason.OtherError,
    };
}
