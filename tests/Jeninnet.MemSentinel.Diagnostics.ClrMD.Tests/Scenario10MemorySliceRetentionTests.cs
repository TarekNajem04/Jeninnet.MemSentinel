//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Scenario 10: hidden Memory slice retains large backing array.
/// </summary>
/// <remarks>
/// Serialized like <see cref="DumpHeapAnalyzerTests"/>: live attach suspends the process for the
/// heap walk, and forced GCs plus a concurrent attach corrupt the observation on loaded runners.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class Scenario10MemorySliceRetentionTests {
    private static ReadOnlyMemory<char> _retainedSlice;
    private static string? _copied;

    /// <summary>
    /// Small ReadOnlyMemory slice retains a 5 MB backing char array.
    /// </summary>
    [TestMethod]
    public void SmallSliceRetainsLargeBackingArray() {
        try {
            var weakLarge = CreateRetainedSlice();

#pragma warning disable S1215 // GC required to show original reference is gone while slice retains backing array.
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
#pragma warning restore S1215

            weakLarge.TryGetTarget(out _).Should().BeTrue();
            var foundBackingArray = MemoryMarshal.TryGetArray(_retainedSlice, out var segment);
            foundBackingArray.Should().BeTrue();
            (segment.Array is not null).Should().BeTrue();
            segment.Array!.Length.Should().BeGreaterThan(1_000_000);

            using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();
            var largeArrayCount = 0;
            foreach(var obj in snapshot.Runtime.Heap.EnumerateObjects()) {
                if(!obj.IsValid || obj.IsFree) {
                    continue;
                }

                if(obj.Type?.Name == "System.Char[]" && (long)obj.Size >= (5 * 1024 * 1024) - 1024) {
                    largeArrayCount++;
                }
            }

            (largeArrayCount >= 1).Should().BeTrue();
        }
        finally {
            _retainedSlice = default;
#pragma warning disable S1215 // Release test references before completing.
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
#pragma warning restore S1215
        }
    }

    /// <summary>
    /// Copied string control case does not retain the large backing array.
    /// </summary>
    [TestMethod]
    public void CopiedStringDoesNotRetainLargeBackingArray() {
        try {
            var weakLarge = CreateCopiedString();

#pragma warning disable S1215 // GC required for control case.
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
#pragma warning restore S1215

            (_copied is not null).Should().BeTrue();
            _copied!.Length.Should().Be(16);
            weakLarge.TryGetTarget(out _).Should().BeFalse();
        }
        finally {
            _copied = null;
#pragma warning disable S1215 // Release test references before completing.
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
#pragma warning restore S1215
        }
    }

    private static WeakReference<char[]> CreateRetainedSlice() {
        var large = new char[5 * 1024 * 1024 / sizeof(char)]; // ~5 MB
        large[0] = 'A';
        large[10] = 'B';
        large[^1] = 'Z';
        var weakLarge = new WeakReference<char[]>(large);
        _retainedSlice = new ReadOnlyMemory<char>(large, 10, 16);
        return weakLarge;
    }

    private static WeakReference<char[]> CreateCopiedString() {
        var large = new char[5 * 1024 * 1024 / sizeof(char)]; // ~5 MB
        large[10] = 'C';
        var weakLarge = new WeakReference<char[]>(large);
        var slice = new ReadOnlyMemory<char>(large, 10, 16);
        _copied = new string(slice.Span); // copy only small data
        return weakLarge;
    }
}
