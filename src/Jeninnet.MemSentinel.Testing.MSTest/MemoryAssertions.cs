//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing.MSTest;

/// <summary>
/// MSTest assertion entry points for <see cref="MemoryLeakProbe"/> and <see cref="MemorySnapshot"/>.
/// </summary>
/// <remarks>
/// Failures throw <see cref="AssertFailedException"/> so Test Explorer reports them as assertion
/// failures rather than errors. Every method validates its arguments before asserting.
/// </remarks>
public static class MemoryAssertions {
    /// <summary>
    /// Captures a snapshot and asserts that no tracked object survived.
    /// </summary>
    /// <param name="probe">The probe to capture.</param>
    /// <returns>The captured snapshot.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="probe"/> is <see langword="null"/>.</exception>
    /// <exception cref="AssertFailedException">At least one tracked object leaked.</exception>
    public static MemorySnapshot ShouldNotHaveLeaked(this MemoryLeakProbe probe) {
        ArgumentNullException.ThrowIfNull(probe);
        var snapshot = probe.Capture();
        snapshot.ShouldNotHaveLeaked();
        return snapshot;
    }

    /// <summary>
    /// Asserts that the snapshot contains no leaked objects.
    /// </summary>
    /// <param name="snapshot">The snapshot to assert on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot"/> is <see langword="null"/>.</exception>
    /// <exception cref="AssertFailedException">At least one object leaked.</exception>
    public static void ShouldNotHaveLeaked(this MemorySnapshot snapshot) {
        ArgumentNullException.ThrowIfNull(snapshot);
        if(snapshot.HasLeaks) {
            throw new AssertFailedException(
                "Expected no leaked objects, but "
                + snapshot.LeakedObjects.Count.ToString(CultureInfo.InvariantCulture)
                + " survived. " + snapshot.Describe());
        }
    }

    /// <summary>
    /// Captures a snapshot and asserts that at least one tracked object survived.
    /// </summary>
    /// <param name="probe">The probe to capture.</param>
    /// <returns>The captured snapshot.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="probe"/> is <see langword="null"/>.</exception>
    /// <exception cref="AssertFailedException">Every tracked object was collected.</exception>
    public static MemorySnapshot ShouldHaveLeaked(this MemoryLeakProbe probe) {
        ArgumentNullException.ThrowIfNull(probe);
        var snapshot = probe.Capture();
        snapshot.ShouldHaveLeaked();
        return snapshot;
    }

    /// <summary>
    /// Asserts that the snapshot contains at least one leaked object.
    /// </summary>
    /// <param name="snapshot">The snapshot to assert on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot"/> is <see langword="null"/>.</exception>
    /// <exception cref="AssertFailedException">No object leaked.</exception>
    public static void ShouldHaveLeaked(this MemorySnapshot snapshot) {
        ArgumentNullException.ThrowIfNull(snapshot);
        if(!snapshot.HasLeaks) {
            throw new AssertFailedException("Expected at least one leaked object, but every tracked object was collected. " + snapshot.Describe());
        }
    }

    /// <summary>
    /// Asserts that the snapshot's allocation traffic does not exceed a budget.
    /// </summary>
    /// <param name="snapshot">The snapshot to assert on.</param>
    /// <param name="maxAllocatedBytes">The maximum allocated bytes allowed, zero or greater.</param>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAllocatedBytes"/> is negative.</exception>
    /// <exception cref="AssertFailedException">Traffic exceeded the budget.</exception>
    public static void ShouldNotExceedTraffic(this MemorySnapshot snapshot, long maxAllocatedBytes) {
        ArgumentNullException.ThrowIfNull(snapshot);
        if(maxAllocatedBytes < 0) {
            throw new ArgumentOutOfRangeException(nameof(maxAllocatedBytes), maxAllocatedBytes, "The traffic budget must be zero or greater.");
        }

        if(snapshot.Traffic.AllocatedBytes > maxAllocatedBytes) {
            throw new AssertFailedException(
                "Expected allocation traffic of at most "
                + maxAllocatedBytes.ToString(CultureInfo.InvariantCulture) + " bytes, but the capture allocated "
                + snapshot.Traffic.AllocatedBytes.ToString(CultureInfo.InvariantCulture) + " bytes.");
        }
    }

    /// <summary>
    /// Asserts that no new leaks appeared since a baseline snapshot.
    /// </summary>
    /// <param name="current">The current snapshot.</param>
    /// <param name="baseline">The earlier baseline snapshot.</param>
    /// <exception cref="ArgumentNullException"><paramref name="current"/> or <paramref name="baseline"/> is <see langword="null"/>.</exception>
    /// <exception cref="AssertFailedException">New leaks appeared since the baseline.</exception>
    public static void ShouldNotHaveGrownSince(this MemorySnapshot current, MemorySnapshot baseline) {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(baseline);

        var diff = current.Diff(baseline);
        if(diff.HasNewLeaks) {
            throw new AssertFailedException(
                "Expected no new leaks since the baseline, but "
                + diff.NewLeaks.Count.ToString(CultureInfo.InvariantCulture) + " appeared. " + current.Describe());
        }
    }
}
