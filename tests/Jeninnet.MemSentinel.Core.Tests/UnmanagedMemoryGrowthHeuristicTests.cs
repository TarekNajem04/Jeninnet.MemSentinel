//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies unmanaged memory growth heuristic behavior.
/// </summary>
[TestClass]
public sealed class UnmanagedMemoryGrowthHeuristicTests {
    /// <summary>
    /// A delta above threshold emits an unmanaged-memory alert with MB delta.
    /// </summary>
    [TestMethod]
    public void DeltaAboveThresholdProducesAlert() {
        var heuristic = new UnmanagedMemoryGrowthHeuristic();
        const long threshold = 250L * 1024L * 1024L;

        var alert = heuristic.Evaluate(privateMemoryBytes: 900L * 1024L * 1024L, managedMemoryBytes: 200L * 1024L * 1024L, thresholdBytes: threshold);

        alert.Should().NotBeNull();
        alert!.Category.Should().Be(LeakCategory.UnmanagedMemoryGrowth);
        alert.Severity.Should().Be(LeakSeverity.Warning);
        alert.TargetName.Should().Be("Process.PrivateMemorySize64");
        alert.Description.Should().Contain("delta");
        alert.Description.Should().Contain("MB");
    }

    /// <summary>
    /// A delta below threshold does not emit.
    /// </summary>
    [TestMethod]
    public void DeltaBelowThresholdDoesNotAlert() {
        var heuristic = new UnmanagedMemoryGrowthHeuristic();
        const long threshold = 250L * 1024L * 1024L;

        var alert = heuristic.Evaluate(privateMemoryBytes: 300L * 1024L * 1024L, managedMemoryBytes: 200L * 1024L * 1024L, thresholdBytes: threshold);

        alert.Should().BeNull();
    }

    /// <summary>
    /// Duplicate alerts are suppressed until the gap materially changes.
    /// </summary>
    [TestMethod]
    public void DuplicateAlertsAreSuppressedUntilMaterialChange() {
        var heuristic = new UnmanagedMemoryGrowthHeuristic();
        const long threshold = 250L * 1024L * 1024L;
        const long managed = 100L * 1024L * 1024L;
        const long privateBytes = 500L * 1024L * 1024L;

        var first = heuristic.Evaluate(privateBytes, managed, threshold);
        var duplicate = heuristic.Evaluate(privateBytes + (10L * 1024L * 1024L), managed, threshold);
        var material = heuristic.Evaluate(privateBytes + (100L * 1024L * 1024L), managed, threshold);

        first.Should().NotBeNull();
        duplicate.Should().BeNull();
        material.Should().NotBeNull();
    }

    /// <summary>
    /// Negative deltas are treated as no growth.
    /// </summary>
    [TestMethod]
    public void NegativeDeltaDoesNotAlert() {
        var heuristic = new UnmanagedMemoryGrowthHeuristic();

        var alert = heuristic.Evaluate(privateMemoryBytes: 100, managedMemoryBytes: 1000, thresholdBytes: 1);

        alert.Should().BeNull();
    }

    /// <summary>
    /// Invalid threshold is rejected.
    /// </summary>
    [TestMethod]
    public void InvalidThresholdIsRejected() {
        var heuristic = new UnmanagedMemoryGrowthHeuristic();
        ArgumentOutOfRangeException? caught = null;

        try {
            heuristic.Evaluate(1000, 100, 0);
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("thresholdBytes");
    }
}
