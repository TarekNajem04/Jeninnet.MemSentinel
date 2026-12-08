//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Application builder extensions for MemSentinel ASP.NET Core integration.
/// </summary>
public static class MemSentinelApplicationBuilderExtensions {
    /// <summary>
    /// Adds MemSentinel request-tracking middleware to the pipeline.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The application builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is <see langword="null"/>.</exception>
    public static IApplicationBuilder UseMemSentinel(this IApplicationBuilder app) {
        ArgumentNullException.ThrowIfNull(app);

        return app.UseMiddleware<MemSentinelMiddleware>();
    }
}
