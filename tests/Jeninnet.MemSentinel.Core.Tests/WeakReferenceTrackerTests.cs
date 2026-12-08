//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies weak-reference tracking behavior.
/// </summary>
[TestClass]
public sealed class WeakReferenceTrackerTests {
    /// <summary>
    /// Register stores metadata for a live target.
    /// </summary>
    [TestMethod]
    public void RegisterStoresEntry() => MSTestAssertions.That(() => {
        var tracker = new WeakReferenceTracker();
        var target = new object();

        var accepted = tracker.Register(target, "my-tag", 3);
        var drained = tracker.DrainPending();
        var entries = tracker.Snapshot();

        accepted.Should().BeTrue();
        drained.Should().Be(1);
        entries.Length.Should().Be(1);
        entries[0].TypeName.Should().Be(typeof(object).FullName);
        entries[0].Tag.Should().Be("my-tag");
        entries[0].MaxSurvivedGen2Collections.Should().Be(3);
        entries[0].Reference.TryGetTarget(out var alive).Should().BeTrue();
        alive.Should().BeSameAs(target);
    });

    /// <summary>
    /// A collected target is released and pruned.
    /// </summary>
    [TestMethod]
    public void CollectedTargetIsPruned() => MSTestAssertions.That(() => {
        var tracker = new WeakReferenceTracker();
        var weak = RegisterCollectedTarget(tracker);

        tracker.DrainPending().Should().Be(1);

        ForceCollect();

        weak.TryGetTarget(out _).Should().BeFalse();
        tracker.PruneDead().Should().Be(1);
        tracker.ActiveCount.Should().Be(0);
    });

    /// <summary>
    /// Register rejects null targets.
    /// </summary>
    [TestMethod]
    public void RegisterRejectsNullTarget() => MSTestAssertions.That(() => {
        var tracker = new WeakReferenceTracker();
        ArgumentNullException? caught = null;

        try {
            tracker.Register(null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("target");
    });

    /// <summary>
    /// Concurrent registrations are thread-safe.
    /// </summary>
    [TestMethod]
    public void ConcurrentRegistrationsAreThreadSafe() => MSTestAssertions.That(() => {
        var tracker = new WeakReferenceTracker(5000);
        var targets = Enumerable.Range(0, 200).Select(_ => new object()).ToArray();

        Parallel.ForEach(targets, target => tracker.Register(target, "parallel"));

        tracker.DrainPending();

        tracker.ActiveCount.Should().Be(200);
        GC.KeepAlive(targets);
    });

    /// <summary>
    /// Register enforces the capacity under sequential use.
    /// </summary>
    [TestMethod]
    public void RegisterEnforcesCapacity() => MSTestAssertions.That(() => {
        var tracker = new WeakReferenceTracker(2);
        var first = new object();
        var second = new object();
        var third = new object();

        tracker.Register(first).Should().BeTrue();
        tracker.Register(second).Should().BeTrue();
        tracker.Register(third).Should().BeFalse();
        GC.KeepAlive(first);
        GC.KeepAlive(second);
        GC.KeepAlive(third);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<object> RegisterCollectedTarget(WeakReferenceTracker tracker) {
        var target = new object();
        tracker.Register(target, "collected");
        return new WeakReference<object>(target);
    }

    private static void ForceCollect() {
#pragma warning disable S1215 // GC.Collect is intentional: the test proves a weak reference is released after collection (no fixed sleep).
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215
    }
}
