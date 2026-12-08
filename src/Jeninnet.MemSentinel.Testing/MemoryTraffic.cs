//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing;

/// <summary>
/// A memory counter reading: process-wide allocated bytes and current managed heap size.
/// </summary>
/// <remarks>
/// <see cref="AllocatedBytes"/> is the cumulative allocation counter
/// (<c>GC.GetTotalAllocatedBytes</c>), so deltas between two readings measure allocation traffic.
/// <see cref="ManagedHeapBytes"/> is the current heap size (<c>GC.GetTotalMemory(false)</c>), which
/// can grow or shrink independently of allocations.
/// </remarks>
public sealed class MemoryTraffic {
    internal MemoryTraffic(long allocatedBytes, long managedHeapBytes) {
        AllocatedBytes = allocatedBytes;
        ManagedHeapBytes = managedHeapBytes;
    }

    /// <summary>
    /// Gets the cumulative number of bytes allocated by the process.
    /// </summary>
    public long AllocatedBytes { get; }

    /// <summary>
    /// Gets the managed heap size in bytes at capture time.
    /// </summary>
    public long ManagedHeapBytes { get; }

    /// <summary>
    /// Reads the current counters.
    /// </summary>
    /// <returns>A traffic reading.</returns>
    public static MemoryTraffic Capture() => new(GC.GetTotalAllocatedBytes(precise: false), GC.GetTotalMemory(forceFullCollection: false));

    /// <summary>
    /// Computes the counter changes since an earlier reading.
    /// </summary>
    /// <param name="earlier">The earlier reading.</param>
    /// <returns>Allocated bytes since <paramref name="earlier"/> and the heap-size change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="earlier"/> is <see langword="null"/>.</exception>
    public MemoryTraffic Delta(MemoryTraffic earlier) {
        ArgumentNullException.ThrowIfNull(earlier);
        return new MemoryTraffic(AllocatedBytes - earlier.AllocatedBytes, ManagedHeapBytes - earlier.ManagedHeapBytes);
    }
}
