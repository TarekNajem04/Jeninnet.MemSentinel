//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies static collection growth heuristic behavior.
/// </summary>
[TestClass]
public sealed class StaticCollectionGrowthHeuristicTests {
    /// <summary>
    /// Monotonic growth in count raises an alert naming declaring type and field.
    /// </summary>
    [TestMethod]
    public void MonotonicCountGrowthProducesAlert() {
        var tracker = new StaticCollectionTracker("MyApp.Cache", "_items", window: 4);

        tracker.Observe(10, 16);
        tracker.Observe(20, 16);
        tracker.Observe(30, 16);
        var alert = tracker.Evaluate();

        // not enough samples yet? window is 4, we observed 3
        alert.Should().BeNull();

        tracker.Observe(40, 16);
        alert = tracker.Evaluate();

        alert.Should().NotBeNull();
        alert!.Category.Should().Be(LeakCategory.StaticCollectionGrowth);
        alert.Severity.Should().Be(LeakSeverity.Warning);
        alert.TargetName.Should().Be("MyApp.Cache._items");
        alert.Description.Should().Contain("MyApp.Cache");
        alert.Description.Should().Contain("_items");
        alert.Description.Should().Contain("Count");
    }

    /// <summary>
    /// Monotonic growth in capacity raises an alert.
    /// </summary>
    [TestMethod]
    public void MonotonicCapacityGrowthProducesAlert() {
        var tracker = new StaticCollectionTracker("MyApp.Cache", "_items", window: 3);

        tracker.Observe(10, 16);
        tracker.Observe(10, 32);
        tracker.Observe(10, 64);
        var alert = tracker.Evaluate();

        alert.Should().NotBeNull();
        alert!.Description.Should().Contain("Capacity");
    }

    /// <summary>
    /// Plateau (stable) sequence never alerts.
    /// </summary>
    [TestMethod]
    public void PlateauDoesNotAlert() {
        var tracker = new StaticCollectionTracker("MyApp.Cache", "_items", window: 3);

        tracker.Observe(10, 16);
        tracker.Observe(20, 32);
        tracker.Observe(20, 32);
        var alert = tracker.Evaluate();

        alert.Should().BeNull();
    }

    /// <summary>
    /// Shrinking sequence never alerts.
    /// </summary>
    [TestMethod]
    public void ShrinkDoesNotAlert() {
        var tracker = new StaticCollectionTracker("MyApp.Cache", "_items", window: 3);

        tracker.Observe(30, 64);
        tracker.Observe(20, 32);
        tracker.Observe(10, 16);
        var alert = tracker.Evaluate();

        alert.Should().BeNull();
    }

    /// <summary>
    /// Growth followed by shrink does not alert.
    /// </summary>
    [TestMethod]
    public void GrowthThenShrinkDoesNotAlert() {
        var tracker = new StaticCollectionTracker("MyApp.Cache", "_items", window: 4);

        tracker.Observe(10, 16);
        tracker.Observe(20, 32);
        tracker.Observe(30, 64);
        tracker.Observe(25, 64);
        var alert = tracker.Evaluate();

        alert.Should().BeNull();
    }

    /// <summary>
    /// Invalid arguments are rejected.
    /// </summary>
    [TestMethod]
    public void InvalidArgumentsAreRejected() {
        AssertThrows<ArgumentException>(() => _ = new StaticCollectionTracker("", "f", 2));
        AssertThrows<ArgumentException>(() => _ = new StaticCollectionTracker("T", "", 2));
        AssertThrows<ArgumentOutOfRangeException>(() => _ = new StaticCollectionTracker("T", "f", 1));

        var tracker = new StaticCollectionTracker("T", "f", 2);
        AssertThrows<ArgumentOutOfRangeException>(() => tracker.Observe(-1, 0));
        AssertThrows<ArgumentOutOfRangeException>(() => tracker.Observe(0, -1));
    }

    private static void AssertThrows<TException>(Action action) where TException : Exception {
        TException? caught = null;
        try {
            action();
        }
        catch(TException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }
}
