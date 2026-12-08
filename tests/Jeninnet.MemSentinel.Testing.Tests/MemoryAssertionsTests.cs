//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing.Tests;

/// <summary>
/// Tests for the MSTest assertion entry points: they pass on the expected state and fail with an
/// actionable message otherwise.
/// </summary>
[TestClass]
public sealed class MemoryAssertionsTests {
    /// <summary>
    /// A snapshot without survivors passes the no-leak assertion.
    /// </summary>
    [TestMethod]
    public void ShouldNotHaveLeakedPassesForEmptySnapshot() => TestSupport.Snapshot(0).ShouldNotHaveLeaked();

    /// <summary>
    /// A snapshot with survivors fails the no-leak assertion and names the leaked type.
    /// </summary>
    [TestMethod]
    public void ShouldNotHaveLeakedFailsWithTypeInMessage() {
        var caught = TestSupport.Catch<AssertFailedException>(
            () => TestSupport.Snapshot(0, ("Sample.Cache", "cache")).ShouldNotHaveLeaked());
        caught.Should().NotBeNull();
        caught!.Message.Should().Contain("Sample.Cache");
        caught.Message.Should().Contain("cache");
    }

    /// <summary>
    /// An empty snapshot fails the must-leak assertion.
    /// </summary>
    [TestMethod]
    public void ShouldHaveLeakedFailsForEmptySnapshot() => TestSupport.Catch<AssertFailedException>(() => TestSupport.Snapshot(0).ShouldHaveLeaked()).Should().NotBeNull();

    /// <summary>
    /// A snapshot with survivors passes the must-leak assertion.
    /// </summary>
    [TestMethod]
    public void ShouldHaveLeakedPassesForLeakingSnapshot() => TestSupport.Snapshot(0, ("Sample.Cache", null)).ShouldHaveLeaked();

    /// <summary>
    /// The traffic helper accepts exactly the budget and rejects one byte less.
    /// </summary>
    [TestMethod]
    public void ShouldNotExceedTrafficEnforcesBudget() {
        var snapshot = TestSupport.Snapshot(1234);
        snapshot.ShouldNotExceedTraffic(1234);
        TestSupport.Catch<AssertFailedException>(() => snapshot.ShouldNotExceedTraffic(1233)).Should().NotBeNull();
    }

    /// <summary>
    /// A negative traffic budget is a caller error, not an assertion failure.
    /// </summary>
    [TestMethod]
    public void ShouldNotExceedTrafficRejectsNegativeBudget() {
        var caught = TestSupport.Catch<ArgumentOutOfRangeException>(
            () => TestSupport.Snapshot(0).ShouldNotExceedTraffic(-1));
        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("maxAllocatedBytes");
    }

    /// <summary>
    /// Growth against a baseline fails when a new survivor appears.
    /// </summary>
    [TestMethod]
    public void ShouldNotHaveGrownSinceFailsOnNewLeak() {
        var baseline = TestSupport.Snapshot(0);
        var current = TestSupport.Snapshot(0, ("Sample.New", null));
        TestSupport.Catch<AssertFailedException>(() => current.ShouldNotHaveGrownSince(baseline)).Should().NotBeNull();
    }

    /// <summary>
    /// Growth against a baseline passes when leaks were resolved.
    /// </summary>
    [TestMethod]
    public void ShouldNotHaveGrownSincePassesWhenResolved() {
        var baseline = TestSupport.Snapshot(0, ("Sample.Old", null));
        TestSupport.Snapshot(0).ShouldNotHaveGrownSince(baseline);
    }

    /// <summary>
    /// A null baseline is rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void ShouldNotHaveGrownSinceRejectsNullBaseline() => TestSupport.Catch<ArgumentNullException>(
            () => TestSupport.Snapshot(0).ShouldNotHaveGrownSince(null!)).Should().NotBeNull();

    /// <summary>
    /// The probe-level assertion captures the snapshot and returns it.
    /// </summary>
    [TestMethod]
    public void ProbeAssertionReturnsCapturedSnapshot() {
        var probe = new MemoryLeakProbe();
        var retained = new byte[256];
        probe.Track(retained, "retained");
        var snapshot = probe.ShouldHaveLeaked();
        snapshot.LeakedObjects.Count.Should().Be(1);
        GC.KeepAlive(retained);
    }
}
