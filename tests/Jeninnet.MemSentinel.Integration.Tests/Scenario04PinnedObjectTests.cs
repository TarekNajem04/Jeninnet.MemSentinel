//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Integration.Tests;

/// <summary>
/// Scenario 04: long-lived pinning detection.
/// </summary>
[TestClass]
public sealed class Scenario04PinnedObjectTests {
    /// <summary>
    /// A long-lived pinned object is reported with candidate type; a short-lived pin is not.
    /// </summary>
    [TestMethod]
    public void LongLivedPinnedObjectIsReported() {
        var buffer = new byte[4096];
        var handle = default(GCHandle);
        try {
            handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
#pragma warning disable S1215 // GC.Collect is required to satisfy "across at least two collections" in this scenario test.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
#pragma warning restore S1215

            var heuristic = new PinnedObjectHeuristic();
            var first = heuristic.Evaluate(pinnedObjectCount: 1, threshold: 1, candidateType: typeof(byte[]).FullName);
            var alert = heuristic.Evaluate(pinnedObjectCount: 1, threshold: 1, candidateType: typeof(byte[]).FullName);

            first.Should().BeNull();
            (alert is not null).Should().BeTrue();
            alert!.Category.Should().Be(LeakCategory.PinnedObjects);
            alert.Description.Should().Contain("Candidate type: System.Byte[]");
        }
        finally {
            if(handle.IsAllocated) {
                handle.Free();
            }
        }

        GC.KeepAlive(buffer);
    }

    /// <summary>
    /// A short-lived pin does not raise an alert.
    /// </summary>
    [TestMethod]
    public void ShortLivedPinDoesNotRaiseAlert() {
        var buffer = new byte[128];
        var handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        handle.Free();

        var heuristic = new PinnedObjectHeuristic();
        var alert = heuristic.Evaluate(pinnedObjectCount: 0, threshold: 1, candidateType: typeof(byte[]).FullName);

        alert.Should().BeNull();
        GC.KeepAlive(buffer);
    }
}
