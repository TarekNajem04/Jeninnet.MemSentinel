//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies LOH fragmentation heuristic behavior.
/// </summary>
[TestClass]
public sealed class LohFragmentationHeuristicTests {
    /// <summary>
    /// Fragmentation above threshold emits alert with top types and mitigation.
    /// </summary>
    [TestMethod]
    public void HighFragmentationProducesAlert() {
        var alert = LohFragmentationHeuristic.Evaluate(
            lohSizeBytes: 1000,
            lohFragmentedBytes: 450,
            thresholdPercent: 40,
            topAllocationTypes: ["System.Byte[]", "System.Char[]", "System.String", "Ignored"]);

        alert.Should().NotBeNull();
        alert!.Category.Should().Be(LeakCategory.LohFragmentation);
        alert.Severity.Should().Be(LeakSeverity.Warning);
        alert.TargetName.Should().Be("GC.GetGCMemoryInfo");
        alert.Description.Should().Contain("45.0%");
        alert.Description.Should().Contain("System.Byte[]");
        alert.Description.Should().Contain("System.Char[]");
        alert.Description.Should().Contain("System.String");
        alert.Description.Should().Contain("ArrayPool<T>");
        alert.Description.Should().NotContain("Ignored");
    }

    /// <summary>
    /// Fragmentation below threshold does not alert.
    /// </summary>
    [TestMethod]
    public void LowFragmentationDoesNotAlert() {
        var alert = LohFragmentationHeuristic.Evaluate(1000, 100, 40, null);

        alert.Should().BeNull();
    }

    /// <summary>
    /// Missing type information is reported as unavailable.
    /// </summary>
    [TestMethod]
    public void MissingTypesReportedAsUnavailable() {
        var alert = LohFragmentationHeuristic.Evaluate(1000, 500, 40, null);

        alert.Should().NotBeNull();
        alert!.Description.Should().Contain("Top LOH types: unavailable");
    }

    /// <summary>
    /// Invalid inputs are rejected.
    /// </summary>
    [TestMethod]
    public void InvalidInputsAreRejected() {
        AssertThrows<ArgumentOutOfRangeException>(() => LohFragmentationHeuristic.Evaluate(-1, 0, 40));
        AssertThrows<ArgumentOutOfRangeException>(() => LohFragmentationHeuristic.Evaluate(0, -1, 40));
        AssertThrows<ArgumentOutOfRangeException>(() => LohFragmentationHeuristic.Evaluate(0, 0, 0));
    }

    /// <summary>
    /// Runtime evaluation path is callable on supported frameworks.
    /// </summary>
    [TestMethod]
    public void RuntimeEvaluationIsCallable() {
#if NET5_0_OR_GREATER
        var _ = LohFragmentationHeuristic.EvaluateFromRuntime(100, ["System.Byte[]"]);
        true.Should().BeTrue();
#else
        true.Should().BeTrue();
#endif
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
