//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies object survival heuristic behavior.
/// </summary>
[TestClass]
public sealed class ObjectSurvivalHeuristicTests {
    /// <summary>
    /// One survived Gen2 cycle at threshold 1 produces a warning.
    /// </summary>
    [TestMethod]
    public void OneSurvivedCycleProducesWarning() {
        var target = new object();
        var entry = new TrackedObjectEntry(new WeakReference<object>(target), "T", "tag", DateTimeOffset.UtcNow, maxSurvivedGen2Collections: 1, initialGen2Count: 10);

        var alert = ObjectSurvivalHeuristic.Evaluate(entry, currentGen2Count: 11);

        alert.Should().NotBeNull();
        alert!.Severity.Should().Be(LeakSeverity.Warning);
        alert.Category.Should().Be(LeakCategory.ObjectSurvival);
        alert.TargetName.Should().Be("T");
        alert.Description.Should().Contain("survived 1 Gen2 GC collections");
        alert.Description.Should().Contain("threshold: 1");
        GC.KeepAlive(target);
    }

    /// <summary>
    /// Two or more survived Gen2 cycles produce a critical alert.
    /// </summary>
    [TestMethod]
    public void TwoSurvivedCyclesProduceCritical() {
        var target = new object();
        var entry = new TrackedObjectEntry(new WeakReference<object>(target), "T", null, DateTimeOffset.UtcNow, maxSurvivedGen2Collections: 2, initialGen2Count: 5);

        var alert = ObjectSurvivalHeuristic.Evaluate(entry, currentGen2Count: 7);

        alert.Should().NotBeNull();
        alert!.Severity.Should().Be(LeakSeverity.Critical);
        alert.Description.Should().Contain("survived 2 Gen2 GC collections");
        GC.KeepAlive(target);
    }

    /// <summary>
    /// Per-watch threshold override is honored.
    /// </summary>
    [TestMethod]
    public void PerWatchThresholdOverrideIsHonored() {
        var target = new object();
        var entry = new TrackedObjectEntry(new WeakReference<object>(target), "T", null, DateTimeOffset.UtcNow, maxSurvivedGen2Collections: 3, initialGen2Count: 0);

        var below = ObjectSurvivalHeuristic.Evaluate(entry, currentGen2Count: 2);
        var atThreshold = ObjectSurvivalHeuristic.Evaluate(entry, currentGen2Count: 3);

        below.Should().BeNull();
        atThreshold.Should().NotBeNull();
        atThreshold!.Severity.Should().Be(LeakSeverity.Critical);
        GC.KeepAlive(target);
    }

    /// <summary>
    /// Collected objects never produce an alert.
    /// </summary>
    [TestMethod]
    public void CollectedObjectProducesNoAlert() {
        var alert = EvaluateAfterCollection();

        alert.Should().BeNull();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static MemoryAlert? EvaluateAfterCollection() {
        var entry = CreateCollectedEntry();
        ForceCollect();
        return ObjectSurvivalHeuristic.Evaluate(entry, 100);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static TrackedObjectEntry CreateCollectedEntry() {
        var target = new object();
        return new TrackedObjectEntry(new WeakReference<object>(target), "T", null, DateTimeOffset.UtcNow, maxSurvivedGen2Collections: 1, initialGen2Count: 0);
    }

    private static void ForceCollect() {
#pragma warning disable S1215 // GC.Collect is intentional: the test proves a collected object never produces an alert.
        for(var i = 0; i < 10; i++) {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }
#pragma warning restore S1215
    }
}
