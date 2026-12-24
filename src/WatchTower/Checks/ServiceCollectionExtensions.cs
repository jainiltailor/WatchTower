using System.Net;

namespace WatchTower.Checks;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the targets (loaded from <paramref name="targetsFile"/> when first needed) and the HTTP checker.
    /// </summary>
    public static IServiceCollection AddWatchTowerChecks(this IServiceCollection services, string targetsFile)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IReadOnlyList<Target>>(_ => TargetsFile.Load(targetsFile));
        services.AddSingleton<IChecker, HttpChecker>();

        services.AddHttpClient(HttpChecker.HttpClientName, client =>
            {
                // Each check sets its own timeout, so the client's single timeout is turned off.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.DefaultRequestHeaders.UserAgent.ParseAdd($"WatchTower/{VersionCommand.Version}");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                // A redirect is reported as its own status, so a moved page is noticed instead of hidden.
                AllowAutoRedirect = false,
                AutomaticDecompression = DecompressionMethods.All,
                // Reconnect now and then, so a target that moves to a new address is followed.
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            });

        return services;
    }
}
