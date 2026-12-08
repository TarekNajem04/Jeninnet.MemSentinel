//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing;

/// <summary>
/// The difference between two <see cref="MemorySnapshot"/> instances.
/// </summary>
public sealed class MemorySnapshotDiff {
    internal MemorySnapshotDiff(IReadOnlyList<LeakedObject> newLeaks, IReadOnlyList<LeakedObject> resolvedLeaks, long newAllocatedBytes) {
        NewLeaks = newLeaks;
        ResolvedLeaks = resolvedLeaks;
        NewAllocatedBytes = newAllocatedBytes;
    }

    /// <summary>
    /// Gets the leaked objects present in the current snapshot but not in the baseline.
    /// </summary>
    public IReadOnlyList<LeakedObject> NewLeaks { get; }

    /// <summary>
    /// Gets the leaked objects present in the baseline but not in the current snapshot.
    /// </summary>
    public IReadOnlyList<LeakedObject> ResolvedLeaks { get; }

    /// <summary>
    /// Gets the allocation traffic added since the baseline snapshot.
    /// </summary>
    public long NewAllocatedBytes { get; }

    /// <summary>
    /// Gets a value indicating whether the current snapshot added leaks.
    /// </summary>
    public bool HasNewLeaks => NewLeaks.Count > 0;
}
