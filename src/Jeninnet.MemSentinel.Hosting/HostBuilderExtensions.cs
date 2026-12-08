//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Hosting;

/// <summary>
/// Hosting registration extensions for MemSentinel worker watchdog.
/// </summary>
public static class HostBuilderExtensions {
    /// <summary>
    /// Registers MemSentinel hosting worker watchdog services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddMemSentinelHosting(this IServiceCollection services) {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<WorkerLoopWatchdog>();
        services.TryAddSingleton<MessageScopeTracker>();
        return services;
    }
}
