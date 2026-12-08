//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies pinned object heuristic behavior.
/// </summary>
[TestClass]
public sealed class PinnedObjectHeuristicTests {
    /// <summary>
    /// Pinned objects across two collections raise a warning with candidate type.
    /// </summary>
    [TestMethod]
    public void PinnedAcrossTwoCollectionsProducesWarning() {
        var heuristic = new PinnedObjectHeuristic();

        var first = heuristic.Evaluate(pinnedObjectCount: 5, threshold: 1, candidateType: "System.Byte[]");
        var second = heuristic.Evaluate(pinnedObjectCount: 6, threshold: 1, candidateType: "System.Byte[]");

        first.Should().BeNull();
        second.Should().NotBeNull();
        second!.Severity.Should().Be(LeakSeverity.Warning);
        second.Category.Should().Be(LeakCategory.PinnedObjects);
        second.TargetName.Should().Be("GCHeapStats.PinnedObjectCount");
        second.Description.Should().Contain("System.Byte[]");
        second.Description.Should().Contain("2");
    }

    /// <summary>
    /// Below threshold does not alert.
    /// </summary>
    [TestMethod]
    public void BelowThresholdDoesNotAlert() {
        var heuristic = new PinnedObjectHeuristic();

        var first = heuristic.Evaluate(0, threshold: 2);
        var second = heuristic.Evaluate(1, threshold: 2);

        first.Should().BeNull();
        second.Should().BeNull();
    }

    /// <summary>
    /// Threshold boundary is respected.
    /// </summary>
    [TestMethod]
    public void ThresholdBoundaryIsRespected() {
        var heuristic = new PinnedObjectHeuristic();

        var atBoundaryFirst = heuristic.Evaluate(2, threshold: 2);
        var atBoundarySecond = heuristic.Evaluate(2, threshold: 2);
        var belowFirst = new PinnedObjectHeuristic().Evaluate(1, threshold: 2);
        var belowSecond = new PinnedObjectHeuristic().Evaluate(1, threshold: 2);

        atBoundaryFirst.Should().BeNull();
        atBoundarySecond.Should().NotBeNull();
        belowFirst.Should().BeNull();
        belowSecond.Should().BeNull();
    }

    /// <summary>
    /// Unsupported runtime metric is skipped without failing.
    /// </summary>
    [TestMethod]
    public void UnsupportedMetricIsSkipped() {
        var heuristic = new PinnedObjectHeuristic();

        var alert = heuristic.Evaluate(pinnedObjectCount: -1, threshold: 1, candidateType: "System.Byte[]");

        alert.Should().BeNull();
    }

    /// <summary>
    /// Alert is not repeated until the condition resets.
    /// </summary>
    [TestMethod]
    public void AlertIsNotRepeatedUntilReset() {
        var heuristic = new PinnedObjectHeuristic();

        heuristic.Evaluate(3, 1);
        var second = heuristic.Evaluate(3, 1);
        var third = heuristic.Evaluate(3, 1);
        heuristic.Evaluate(0, 1); // reset
        heuristic.Evaluate(3, 1);
        var afterResetSecond = heuristic.Evaluate(3, 1);

        second.Should().NotBeNull();
        third.Should().BeNull();
        afterResetSecond.Should().NotBeNull();
    }

    /// <summary>
    /// Missing candidate type is reported as unavailable.
    /// </summary>
    [TestMethod]
    public void MissingCandidateTypeReportedAsUnavailable() {
        var heuristic = new PinnedObjectHeuristic();
        heuristic.Evaluate(2, 1);
        var alert = heuristic.Evaluate(2, 1, candidateType: null);

        alert.Should().NotBeNull();
        alert!.Description.Should().Contain("unavailable");
    }
}
