//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Tests for the runtime diagnostics listener (event-driven GC hooks).
/// </summary>
[TestClass]
public sealed class RuntimeDiagnosticsListenerTests {
    /// <summary>
    /// GC end and heap stats callbacks are invoked for matching source events.
    /// </summary>
    [TestMethod]
    public void GcEndAndHeapStatsCallbacksAreInvoked() {
        var sourceName = "MemSentinel.Test.Runtime." + Guid.NewGuid().ToString("N");
        var gcEnds = 0;
        GcHeapStatsEvent? heapStats = null;

        using var listener = new RuntimeDiagnosticsListener(
            onGcEnd: _ => gcEnds++,
            onHeapStats: stats => heapStats = stats,
            sourceName: sourceName);
        listener.Enable();

        using var source = new TestRuntimeEventSource(sourceName);
        source.GCEnd_V1(2);
        source.GCHeapStats_V1(10, 20, 30, 40, 5);

        gcEnds.Should().Be(1);
        heapStats.Should().NotBeNull();
        heapStats!.Value.GenerationSize0.Should().Be(10UL);
        heapStats.Value.GenerationSize1.Should().Be(20UL);
        heapStats.Value.GenerationSize2.Should().Be(30UL);
        heapStats.Value.LohSize.Should().Be(40UL);
        heapStats.Value.PinnedObjectCount.Should().Be(5U);
    }

    /// <summary>
    /// Enable and Disable are idempotent.
    /// </summary>
    [TestMethod]
    public void EnableAndDisableAreIdempotent() {
        var sourceName = "MemSentinel.Test.Runtime." + Guid.NewGuid().ToString("N");
        var count = 0;

        using var listener = new RuntimeDiagnosticsListener(onGcEnd: _ => count++, sourceName: sourceName);
        listener.Enable();
        listener.Enable();

        using(var source = new TestRuntimeEventSource(sourceName)) {
            source.GCEnd_V1(1);
        }

        listener.Disable();
        listener.Disable();
        using(var source = new TestRuntimeEventSource(sourceName)) {
            source.GCEnd_V1(1);
        }

        count.Should().Be(1);
    }

    /// <summary>
    /// Dispose unsubscribes cleanly.
    /// </summary>
    [TestMethod]
    public void DisposeUnsubscribes() {
        var sourceName = "MemSentinel.Test.Runtime." + Guid.NewGuid().ToString("N");
        var count = 0;
        var listener = new RuntimeDiagnosticsListener(onGcEnd: _ => count++, sourceName: sourceName);
        listener.Enable();
        listener.Dispose();

        using var source = new TestRuntimeEventSource(sourceName);
        source.GCEnd_V1(0);

        count.Should().Be(0);
    }

    /// <summary>
    /// Sampled allocation callback fires with type, size, and a bounded call stack.
    /// </summary>
    [TestMethod]
    public void SampledAllocationCallbackFiresWithTypeAndSize() {
        var sourceName = "MemSentinel.Test.Runtime." + Guid.NewGuid().ToString("N");
        SampledAllocationEvent? received = null;

        using var listener = new RuntimeDiagnosticsListener(
            sourceName: sourceName,
            onSampledAllocation: e => received = e,
            enableAllocationSampling: true);
        listener.Enable();

        using var source = new TestRuntimeEventSource(sourceName);
        source.AllocationSampled("System.Byte[]", 1024);

        received.Should().NotBeNull();
        received!.Value.TypeName.Should().Be("System.Byte[]");
        received.Value.ObjectSizeBytes.Should().Be(1024L);
        received.Value.CallStack.Should().NotBeNull();
        (received.Value.CallStack!.Length <= 2048).Should().BeTrue();
    }

    /// <summary>
    /// Sampling stays silent when the opt-in flag is off.
    /// </summary>
    [TestMethod]
    public void SampledAllocationIgnoredWhenDisabled() {
        var sourceName = "MemSentinel.Test.Runtime." + Guid.NewGuid().ToString("N");
        var count = 0;

        using var listener = new RuntimeDiagnosticsListener(
            sourceName: sourceName,
            onSampledAllocation: _ => count++);
        listener.Enable();

        using var source = new TestRuntimeEventSource(sourceName);
        source.AllocationSampled("System.Byte[]", 64);

        count.Should().Be(0);
    }

    /// <summary>
    /// Samples without a type name are ignored.
    /// </summary>
    [TestMethod]
    public void SampledAllocationWithoutTypeNameIsIgnored() {
        var sourceName = "MemSentinel.Test.Runtime." + Guid.NewGuid().ToString("N");
        var count = 0;

        using var listener = new RuntimeDiagnosticsListener(
            sourceName: sourceName,
            onSampledAllocation: _ => count++,
            enableAllocationSampling: true);
        listener.Enable();

        using var source = new TestRuntimeEventSource(sourceName);
        source.AllocationSampled(string.Empty, 64);

        count.Should().Be(0);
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
