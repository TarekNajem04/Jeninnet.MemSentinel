//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Marker for scoped services that should be tracked by MemSentinel request middleware.
/// </summary>
public interface IScopedLeakWatchTarget {
    /// <summary>
    /// Gets the capturing singleton name when known.
    /// </summary>
    string? CapturingSingletonName => null;
}
