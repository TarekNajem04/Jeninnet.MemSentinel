//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies sampled allocation aggregation and top-type reporting.
/// </summary>
[TestClass]
public sealed class SampledAllocationTrackerTests {
    /// <summary>
    /// Tracked bytes accumulate per type.
    /// </summary>
    [TestMethod]
    public void TrackAggregatesBytesPerType() {
        var tracker = new SampledAllocationTracker();

        tracker.Track(new SampledAllocationEvent("System.Byte[]", 300, null));
        tracker.Track(new SampledAllocationEvent("System.Int32[]", 100, null));
        tracker.Track(new SampledAllocationEvent("System.Byte[]", 200, null));

        tracker.TrackedTypeCount.Should().Be(2);
        tracker.DroppedTypeCount.Should().Be(0);

        var top = tracker.GetTopTypes(2);
        top.Count.Should().Be(2);
        top[0].Should().Be("System.Byte[]");
        top[1].Should().Be("System.Int32[]");
    }

    /// <summary>
    /// Samples without a type name are ignored.
    /// </summary>
    [TestMethod]
    public void TrackIgnoresUnnamedSamples() {
        var tracker = new SampledAllocationTracker();

        tracker.Track(new SampledAllocationEvent("", 100, null));
        tracker.Track(new SampledAllocationEvent(null!, 100, null));

        tracker.TrackedTypeCount.Should().Be(0);
        tracker.DroppedTypeCount.Should().Be(0);
    }

    /// <summary>
    /// The type table is bounded and overflow is counted.
    /// </summary>
    [TestMethod]
    public void BoundedTableDropsNewTypes() {
        var tracker = new SampledAllocationTracker(maxTypes: 2);

        tracker.Track(new SampledAllocationEvent("A", 100, null));
        tracker.Track(new SampledAllocationEvent("B", 100, null));
        tracker.Track(new SampledAllocationEvent("C", 100, null));

        tracker.TrackedTypeCount.Should().Be(2);
        tracker.DroppedTypeCount.Should().Be(1);
    }

    /// <summary>
    /// Top types honor the requested count.
    /// </summary>
    [TestMethod]
    public void GetTopTypesHonorsCount() {
        var tracker = new SampledAllocationTracker();
        tracker.Track(new SampledAllocationEvent("A", 100, null));
        tracker.Track(new SampledAllocationEvent("B", 300, null));
        tracker.Track(new SampledAllocationEvent("C", 200, null));

        var top = tracker.GetTopTypes(2);
        top.Count.Should().Be(2);
        top[0].Should().Be("B");
        top[1].Should().Be("C");

        tracker.GetTopTypes(0).Count.Should().Be(0);
    }

    /// <summary>
    /// Constructor rejects non-positive capacity.
    /// </summary>
    [TestMethod]
    public void ConstructorRejectsNonPositiveMaxTypes() {
        foreach(var maxTypes in new[] { 0, -1 }) {
            ArgumentOutOfRangeException? caught = null;
            try {
                _ = new SampledAllocationTracker(maxTypes);
            }
            catch(ArgumentOutOfRangeException ex) {
                caught = ex;
            }

            caught.Should().NotBeNull();
            caught!.ParamName.Should().Be("maxTypes");
        }
    }

    /// <summary>
    /// Top types reject a negative count.
    /// </summary>
    [TestMethod]
    public void GetTopTypesRejectsNegativeCount() {
        var tracker = new SampledAllocationTracker();

        ArgumentOutOfRangeException? caught = null;
        try {
            tracker.GetTopTypes(-1);
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("count");
    }
}
