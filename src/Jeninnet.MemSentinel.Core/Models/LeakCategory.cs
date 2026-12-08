//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Models;

/// <summary>
/// Identifies the category of a detected memory issue.
/// </summary>
public enum LeakCategory {
    /// <summary>
    /// An object survived longer than its expected lifetime across Gen2 garbage collections.
    /// </summary>
    ObjectSurvival = 0,

    /// <summary>
    /// Unmanaged memory usage is growing without a matching managed-memory explanation.
    /// </summary>
    UnmanagedMemoryGrowth = 1,

    /// <summary>
    /// The large object heap shows fragmentation or abnormal growth.
    /// </summary>
    LohFragmentation = 2,

    /// <summary>
    /// Pinned objects are preventing compaction or causing memory pressure.
    /// </summary>
    PinnedObjects = 3,

    /// <summary>
    /// A static or long-lived collection is growing without bound.
    /// </summary>
    StaticCollectionGrowth = 4,

    /// <summary>
    /// A closure or callback captured an object and extended its lifetime.
    /// </summary>
    ClosureCapture = 5,

    /// <summary>
    /// An event subscription is keeping a subscriber alive.
    /// </summary>
    EventSubscription = 6,

    /// <summary>
    /// The managed heap (Gen2) shows sustained growth across post-collection samples.
    /// </summary>
    ManagedHeapGrowth = 7,
}
