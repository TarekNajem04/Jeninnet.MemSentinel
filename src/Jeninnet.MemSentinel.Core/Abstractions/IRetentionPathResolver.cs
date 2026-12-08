//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Abstractions;

/// <summary>
/// Resolves a retention path that explains why a tracked object is still reachable.
/// </summary>
/// <remarks>
/// Implementations may use deep diagnostics such as ClrMD. Core contracts must not expose ClrMD types.
/// </remarks>
public interface IRetentionPathResolver {
    /// <summary>
    /// Attempts to resolve a retention path for the specified target.
    /// </summary>
    /// <param name="target">The tracked object to inspect.</param>
    /// <returns>
    /// A human-readable retention path when one can be resolved; otherwise <see langword="null"/>.
    /// </returns>
    string? ResolveRetainingPath(object target);
}
