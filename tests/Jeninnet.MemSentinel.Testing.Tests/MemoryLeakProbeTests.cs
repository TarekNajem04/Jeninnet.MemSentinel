//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing.Tests;

/// <summary>
/// Tests for the weak-reference probe: a real leak is reported, garbage is not, and the probe
/// never keeps a tracked object alive.
/// </summary>
[TestClass]
public sealed class MemoryLeakProbeTests {
    /// <summary>
    /// A retained object survives and is reported with its type and tag.
    /// </summary>
    [TestMethod]
    public void RetainedObjectIsReportedAsLeak() {
        var probe = new MemoryLeakProbe();
        var retained = new byte[1024];
        probe.Track(retained, "retained");

        var snapshot = probe.Capture();

        snapshot.HasLeaks.Should().BeTrue();
        snapshot.LeakedObjects.Count.Should().Be(1);
        snapshot.LeakedObjects[0].Tag.Should().Be("retained");
        snapshot.LeakedObjects[0].TypeName.Should().Contain("Byte");
        snapshot.TrackedCount.Should().Be(1);
        GC.KeepAlive(retained);
    }

    /// <summary>
    /// An object with no root after tracking is collected: the probe is not a leak source itself.
    /// </summary>
    [TestMethod]
    public void CollectedObjectIsNotReportedAsLeak() {
        var probe = new MemoryLeakProbe();
        TrackTransient(probe);

        var snapshot = probe.Capture();

        snapshot.HasLeaks.Should().BeFalse();
        snapshot.LeakedObjects.Count.Should().Be(0);
        snapshot.TrackedCount.Should().Be(1);
    }

    /// <summary>
    /// The last snapshot is exposed after a capture.
    /// </summary>
    [TestMethod]
    public void LastSnapshotIsSetAfterCapture() {
        var probe = new MemoryLeakProbe();
        probe.LastSnapshot.Should().BeNull();
        TrackTransient(probe);
        var snapshot = probe.Capture();
        probe.LastSnapshot.Should().NotBeNull();
        ReferenceEquals(probe.LastSnapshot, snapshot).Should().BeTrue();
    }

    /// <summary>
    /// Tracking a null target is rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void TrackRejectsNull() {
        var probe = new MemoryLeakProbe();
        var caught = TestSupport.Catch<ArgumentNullException>(() => probe.Track(null!));
        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("target");
    }

    /// <summary>
    /// Exceeding the configured capacity fails loudly instead of silently dropping a target.
    /// </summary>
    [TestMethod]
    public void CapacityIsEnforced() {
        var probe = new MemoryLeakProbe(new MemoryProbeOptions { Capacity = 1 });
        probe.Track(new object());
        var caught = TestSupport.Catch<InvalidOperationException>(() => probe.Track(new object()));
        caught.Should().NotBeNull();
    }

    /// <summary>
    /// Options reject values outside their documented ranges.
    /// </summary>
    [TestMethod]
    public void OptionsValidateRejectsInvalidValues() {
        TestSupport.Catch<ArgumentOutOfRangeException>(
            () => new MemoryProbeOptions { Capacity = 0 }.Validate()).Should().NotBeNull();
        TestSupport.Catch<ArgumentOutOfRangeException>(
            () => new MemoryProbeOptions { CollectionRounds = 0 }.Validate()).Should().NotBeNull();
        TestSupport.Catch<ArgumentOutOfRangeException>(
            () => new MemoryProbeOptions { CollectionRounds = 11 }.Validate()).Should().NotBeNull();
    }

    /// <summary>
    /// The probe copies options, so mutating the source afterwards changes nothing.
    /// </summary>
    [TestMethod]
    public void ProbeClonesOptions() {
        var options = new MemoryProbeOptions { Capacity = 2 };
        var probe = new MemoryLeakProbe(options);
        options.Capacity = 1;
        probe.Track(new object());
        probe.Track(new object());
        TestSupport.Catch<InvalidOperationException>(() => probe.Track(new object())).Should().NotBeNull();
    }

    /// <summary>
    /// A captured snapshot never carries negative allocation traffic.
    /// </summary>
    [TestMethod]
    public void CaptureTrafficIsNonNegative() {
        var probe = new MemoryLeakProbe();
        TrackTransient(probe);
        probe.Capture().Traffic.AllocatedBytes.Should().BeGreaterThanOrEqualTo(0);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void TrackTransient(MemoryLeakProbe probe) {
        var transient = new byte[1024];
        probe.Track(transient, "transient");
    }
}
