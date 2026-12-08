//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Abstractions;

/// <summary>
/// Describes a named memory-leak heuristic.
/// </summary>
public interface ILeakHeuristic {
    /// <summary>
    /// Gets the stable diagnostic name of this heuristic.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the leak category produced by this heuristic.
    /// </summary>
    LeakCategory Category { get; }
}
