//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// DI registration extensions for MemSentinel ASP.NET Core integration.
/// </summary>
public static class MemSentinelServiceCollectionExtensions {
    /// <summary>
    /// Registers MemSentinel services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional options configuration.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddMemSentinel(this IServiceCollection services, Action<MemSentinelOptions>? configure = null) {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<MemSentinelOptions>()
            .BindConfiguration("MemSentinel")
            .Configure(options => configure?.Invoke(options))
            .PostConfigure(static options => options.Validate());

        services.TryAddSingleton(static sp => {
            var options = sp.GetRequiredService<IOptionsMonitor<MemSentinelOptions>>().CurrentValue;
            return new MemSentinelAlertStore(options.ReportMaxRecentAlerts, options.ReportMaxIncidents);
        });
        services.TryAddSingleton(static sp => {
            var options = sp.GetRequiredService<IOptionsMonitor<MemSentinelOptions>>().CurrentValue;
            IAlertSink sink = sp.GetRequiredService<MemSentinelAlertStore>();
            return options.EnableTelemetry ? new MemSentinelTelemetryAlertSink(sink) : sink;
        });
        services.TryAddSingleton<RequestBoundaryLeakTracker>();
        services.TryAddSingleton<IMemSentinel>(static sp => {
            var monitor = sp.GetRequiredService<IOptionsMonitor<MemSentinelOptions>>();
            var sink = sp.GetRequiredService<IAlertSink>();
            // Live predicate: an IConfiguration reload pauses Watch and the monitor loop
            // instead of only affecting the middleware.
            return new CoreSentinelEngine(sink, monitor.CurrentValue, isEnabled: () => monitor.CurrentValue.Enabled);
        });
        services.TryAddSingleton<MemSentinelMiddleware>();

        return services;
    }
}
