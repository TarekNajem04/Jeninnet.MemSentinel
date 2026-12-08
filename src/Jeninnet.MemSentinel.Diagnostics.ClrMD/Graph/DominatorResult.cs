//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Represents the result of dominator and retained-size analysis over a reference graph.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="DominatorResult"/> class.
/// Only root-reachable memory counts: unreachable objects are excluded because the next
/// collection would reclaim them without any action.
/// </remarks>
/// <param name="retainedBytes">Retained bytes keyed by object address.</param>
/// <param name="immediateDominators">Immediate dominators keyed by object address (<see langword="null"/> for roots and root-shared nodes).</param>
/// <param name="isApproximate"><see langword="true"/> when budgets forced shallow object-size sums instead of exact dominators.</param>
/// <exception cref="ArgumentNullException">A collection argument is <see langword="null"/>.</exception>
public sealed class DominatorResult(
    IReadOnlyDictionary<ulong, ulong> retainedBytes,
    IReadOnlyDictionary<ulong, ulong?> immediateDominators,
    bool isApproximate) {
    /// <summary>
    /// Gets retained bytes keyed by object address: the memory freeing the object would release.
    /// </summary>
    public IReadOnlyDictionary<ulong, ulong> RetainedBytes { get; } = retainedBytes ?? throw new ArgumentNullException(nameof(retainedBytes));

    /// <summary>
    /// Gets immediate dominators keyed by object address; <see langword="null"/> for roots and for
    /// nodes reachable from several roots (dominated only by the root set, attributed to no root).
    /// </summary>
    public IReadOnlyDictionary<ulong, ulong?> ImmediateDominators { get; } = immediateDominators ?? throw new ArgumentNullException(nameof(immediateDominators));

    /// <summary>
    /// Gets a value indicating whether the result is a labeled approximation (shallow sums) rather
    /// than an exact dominator computation.
    /// </summary>
    public bool IsApproximate { get; } = isApproximate;
}
