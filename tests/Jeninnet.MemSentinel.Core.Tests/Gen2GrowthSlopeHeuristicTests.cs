//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies Gen2 growth slope heuristic behavior.
/// </summary>
[TestClass]
public sealed class Gen2GrowthSlopeHeuristicTests {
    /// <summary>
    /// A sustained rising series produces a growth alert with confidence.
    /// </summary>
    [TestMethod]
    public void RisingSeriesProducesGrowthAlert() {
        long[] samples = [100, 120, 140, 160, 180, 200, 220, 240];

        var alert = Gen2GrowthSlopeHeuristic.Evaluate(samples, warmupSamples: 0, windowSize: 8, slopeThresholdBytesPerSample: 0);

        alert.Should().NotBeNull();
        alert!.Category.Should().Be(LeakCategory.ManagedHeapGrowth);
        alert.Severity.Should().Be(LeakSeverity.Warning);
        alert.TargetName.Should().Be("GC.GetTotalMemory");
        alert.Description.Should().Contain("slope");
        alert.Description.Should().Contain("confidence");
        alert.Description.Should().Contain("warm-up excluded: 0");
    }

    /// <summary>
    /// Warm-up samples are excluded before slope evaluation.
    /// </summary>
    [TestMethod]
    public void WarmupSamplesAreExcluded() {
        long[] samples = [0, 500, 1000, 100, 100, 100, 100, 100];

        var alert = Gen2GrowthSlopeHeuristic.Evaluate(samples, warmupSamples: 3, windowSize: 5, slopeThresholdBytesPerSample: 0);

        alert.Should().BeNull();
    }

    /// <summary>
    /// Flat series never alerts.
    /// </summary>
    [TestMethod]
    public void FlatSeriesDoesNotAlert() {
        long[] samples = [500, 500, 500, 500, 500, 500];

        var alert = Gen2GrowthSlopeHeuristic.Evaluate(samples, warmupSamples: 0, windowSize: 6, slopeThresholdBytesPerSample: 0);

        alert.Should().BeNull();
    }

    /// <summary>
    /// Shrinking series never alerts.
    /// </summary>
    [TestMethod]
    public void ShrinkingSeriesDoesNotAlert() {
        long[] samples = [1000, 900, 800, 700, 600, 500];

        var alert = Gen2GrowthSlopeHeuristic.Evaluate(samples, warmupSamples: 0, windowSize: 6, slopeThresholdBytesPerSample: 0);

        alert.Should().BeNull();
    }

    /// <summary>
    /// Noisy but overall rising series still alerts when slope is positive.
    /// </summary>
    [TestMethod]
    public void NoisyRisingSeriesProducesAlert() {
        long[] samples = [100, 90, 130, 110, 160, 140, 190, 170, 220];

        var alert = Gen2GrowthSlopeHeuristic.Evaluate(samples, warmupSamples: 0, windowSize: 9, slopeThresholdBytesPerSample: 0);

        alert.Should().NotBeNull();
        alert!.Description.Should().Contain("slope");
    }

    /// <summary>
    /// A positive slope below the configured threshold does not alert.
    /// </summary>
    [TestMethod]
    public void SlopeBelowThresholdDoesNotAlert() {
        long[] samples = [100, 101, 102, 103, 104, 105];

        var alert = Gen2GrowthSlopeHeuristic.Evaluate(samples, warmupSamples: 0, windowSize: 6, slopeThresholdBytesPerSample: 10);

        alert.Should().BeNull();
    }

    /// <summary>
    /// Insufficient samples after warm-up do not alert.
    /// </summary>
    [TestMethod]
    public void InsufficientSamplesDoNotAlert() {
        long[] samples = [100, 200, 300];

        var alert = Gen2GrowthSlopeHeuristic.Evaluate(samples, warmupSamples: 2, windowSize: 10, slopeThresholdBytesPerSample: 0);

        alert.Should().BeNull();
    }
}
