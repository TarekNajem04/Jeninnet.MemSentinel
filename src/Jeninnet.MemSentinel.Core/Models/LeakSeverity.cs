//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Models;

/// <summary>
/// Represents the severity of a memory-leak alert.
/// </summary>
public enum LeakSeverity {
    /// <summary>
    /// Indicates an informational observation that does not require immediate action.
    /// </summary>
    Info = 0,

    /// <summary>
    /// Indicates a suspicious trend that should be investigated.
    /// </summary>
    Warning = 1,

    /// <summary>
    /// Indicates a high-confidence leak signal that requires attention.
    /// </summary>
    Critical = 2,
}
