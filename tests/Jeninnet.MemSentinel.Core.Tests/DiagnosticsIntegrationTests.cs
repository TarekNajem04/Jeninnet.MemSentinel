//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Integration tests for diagnostics listener and heuristics.
/// </summary>
[TestClass]
public sealed class DiagnosticsIntegrationTests {
    /// <summary>
    /// Synthetic GC events drive the listener and produce an unmanaged-memory alert.
    /// </summary>
    [TestMethod]
    public void SyntheticGcEndDrivesUnmanagedMemoryGrowthAlert() {
        var sourceName = "MemSentinel.Test.Diag." + Guid.NewGuid().ToString("N");
        var heuristic = new UnmanagedMemoryGrowthHeuristic();
        MemoryAlert? observed = null;
        const long threshold = 250L * 1024L * 1024L;

        using var listener = new RuntimeDiagnosticsListener(
            onGcEnd: _ =>                 // Simulate process private bytes much larger than managed heap.
                observed = heuristic.Evaluate(
                    privateMemoryBytes: 900L * 1024L * 1024L,
                    managedMemoryBytes: 200L * 1024L * 1024L,
                    thresholdBytes: threshold),
            sourceName: sourceName);
        listener.Enable();

        using var source = new TestRuntimeEventSource(sourceName);
        source.GCEnd_V1(2);

        observed.Should().NotBeNull();
        observed!.Category.Should().Be(LeakCategory.UnmanagedMemoryGrowth);
        observed.Description.Should().Contain("MB");
    }

    /// <summary>
    /// Synthetic GC heap stats drive the listener and produce a LOH fragmentation alert.
    /// </summary>
    [TestMethod]
    public void SyntheticHeapStatsDrivesLohFragmentationAlert() {
        var sourceName = "MemSentinel.Test.Diag." + Guid.NewGuid().ToString("N");
        MemoryAlert? observed = null;

        using var listener = new RuntimeDiagnosticsListener(
            onHeapStats: stats =>                 // Use injected LOH size/fragmentation values (deterministic). The event confirms the harness path.
                observed = LohFragmentationHeuristic.Evaluate(
                    lohSizeBytes: (long)stats.LohSize,
                    lohFragmentedBytes: (long)stats.LohSize / 2,
                    thresholdPercent: 40,
                    topAllocationTypes: ["System.Byte[]", "System.Char[]", "System.Int32[]"]),
            sourceName: sourceName);
        listener.Enable();

        using var source = new TestRuntimeEventSource(sourceName);
        source.GCHeapStats_V1(10, 20, 30, 1000, 0);

        observed.Should().NotBeNull();
        observed!.Category.Should().Be(LeakCategory.LohFragmentation);
        observed.Description.Should().Contain("System.Byte[]");
        observed.Description.Should().Contain("ArrayPool<T>");
    }

    /// <summary>
    /// Sampled allocations feed the LOH top-type path end to end.
    /// </summary>
    [TestMethod]
    public void SampledAllocationsFeedLohTopTypes() {
        var sourceName = "MemSentinel.Test.Diag." + Guid.NewGuid().ToString("N");
        var tracker = new SampledAllocationTracker();

        using var listener = new RuntimeDiagnosticsListener(
            sourceName: sourceName,
            onSampledAllocation: tracker.Track,
            enableAllocationSampling: true);
        listener.Enable();

        using var source = new TestRuntimeEventSource(sourceName);
        source.AllocationSampled("System.Int32[]", 100);
        source.AllocationSampled("System.Byte[]", 500);
        source.AllocationSampled("System.Byte[]", 100);

        var top = tracker.GetTopTypes(3);
        top.Count.Should().Be(2);
        top[0].Should().Be("System.Byte[]");

        var alert = LohFragmentationHeuristic.Evaluate(
            lohSizeBytes: 1000,
            lohFragmentedBytes: 600,
            thresholdPercent: 40,
            topAllocationTypes: top);

        alert.Should().NotBeNull();
        alert!.Description.Should().Contain("System.Byte[]");
    }

    private sealed class TestRuntimeEventSource(string name) : EventSource(name) {
        [Event(2, Level = EventLevel.Informational)]
        public void GCEnd_V1(int Depth) => WriteEvent(2, Depth);

        [Event(4, Level = EventLevel.Informational)]
        public void GCHeapStats_V1(ulong GenerationSize0, ulong GenerationSize1, ulong GenerationSize2, ulong GenerationSize3, uint PinnedObjectCount) => WriteEvent(4, GenerationSize0, GenerationSize1, GenerationSize2, GenerationSize3, PinnedObjectCount);

        /// <summary>
        /// Test-only sampled allocation event. PascalCase parameter names are intentional: EventSource derives payload names from parameter names, and these must match the runtime manifest exactly.
        /// </summary>
        /// <param name="TypeName">The allocated type name.</param>
        /// <param name="ObjectSize">The sampled object size in bytes.</param>
        [Event(303, Level = EventLevel.Informational)]
        public void AllocationSampled(string TypeName, long ObjectSize) => WriteEvent(303, TypeName, ObjectSize);
    }
}
