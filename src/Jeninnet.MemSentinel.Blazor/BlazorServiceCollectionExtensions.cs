//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Blazor;

/// <summary>
/// DI registration extensions for MemSentinel Blazor integration.
/// </summary>
public static class BlazorServiceCollectionExtensions {
    /// <summary>
    /// Registers MemSentinel Blazor circuit and component tracking services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddMemSentinelBlazor(this IServiceCollection services) {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<ComponentLifecycleWatcher>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<CircuitHandler, CircuitMemoryTracker>());
        return services;
    }
}
