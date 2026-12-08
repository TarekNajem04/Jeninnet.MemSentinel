//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Endpoint mapping for the MemSentinel diagnostics report.
/// </summary>
public static class MemSentinelEndpointRouteBuilderExtensions {
    /// <summary>
    /// Maps the MemSentinel diagnostics report endpoint when <see cref="MemSentinelOptions.EnableReportEndpoint"/> is enabled.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The endpoint route builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoints"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The endpoint is disabled by default. Enable it only in trusted environments and protect it with authentication/authorization,
    /// because it exposes runtime memory posture and suspected leak targets.
    /// </remarks>
    public static IEndpointRouteBuilder MapMemSentinelReport(this IEndpointRouteBuilder endpoints) {
        ArgumentNullException.ThrowIfNull(endpoints);

        var options = endpoints.ServiceProvider.GetRequiredService<IOptionsMonitor<MemSentinelOptions>>().CurrentValue;
        if(!options.EnableReportEndpoint) {
            return endpoints;
        }

        var store = endpoints.ServiceProvider.GetRequiredService<MemSentinelAlertStore>();
        endpoints.MapGet(options.ReportPath, () => Results.Ok(store.CreateReport()))
            .WithName("MemSentinelReport")
            .WithDisplayName("MemSentinel diagnostics report");

        return endpoints;
    }
}
