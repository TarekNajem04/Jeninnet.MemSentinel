//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for dominator and retained-size analysis over bounded reference graphs.
/// </summary>
/// <remarks>
/// Serialized like <see cref="DumpHeapAnalyzerTests"/>: the live resolver test walks the suspended
/// heap, and a concurrent attach starves it so retained bytes are missed on loaded runners.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class DominatorAnalysisTests {
    private static RetentionProbe? _liveRoot;

    /// <summary>
    /// A chain retains transitively: each node retains itself plus everything it dominates.
    /// </summary>
    [TestMethod]
    public void ChainRetainsTransitively() {
        var graph = BuildGraph(
            [(1, "Root", 10), (2, "A", 20), (3, "B", 30)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
                [3] = [2],
            });
        var roots = Roots((1, "Handle", "R"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes[3].Should().Be(30UL);
        result.RetainedBytes[2].Should().Be(50UL);
        result.RetainedBytes[1].Should().Be(60UL);
        result.ImmediateDominators[3].Should().Be((ulong?)2);
        result.ImmediateDominators[2].Should().Be((ulong?)1);
        result.ImmediateDominators[1].Should().BeNull();
    }

    /// <summary>
    /// A diamond shares correctly: the join is dominated by the fork, not by either branch.
    /// </summary>
    [TestMethod]
    public void DiamondSharesCorrectly() {
        var graph = BuildGraph(
            [(1, "Root", 10), (2, "A", 20), (3, "B", 30), (4, "C", 40), (5, "D", 50)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
                [3] = [2],
                [4] = [2],
                [5] = [3, 4],
            });
        var roots = Roots((1, "Handle", "R"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes[5].Should().Be(50UL);
        result.RetainedBytes[3].Should().Be(30UL);
        result.RetainedBytes[4].Should().Be(40UL);
        result.RetainedBytes[2].Should().Be(140UL);
        result.RetainedBytes[1].Should().Be(150UL);
        result.ImmediateDominators[5].Should().Be((ulong?)2);
    }

    /// <summary>
    /// Disjoint roots partition the heap: each root retains exactly its own subgraph.
    /// </summary>
    [TestMethod]
    public void MultipleRootsPartition() {
        var graph = BuildGraph(
            [(1, "Root1", 5), (2, "X", 10), (6, "Root2", 7), (7, "Y", 20)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
                [7] = [6],
            });
        var roots = Roots((1, "Handle", "R1"), (6, "Handle", "R2"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes[2].Should().Be(10UL);
        result.RetainedBytes[7].Should().Be(20UL);
        result.RetainedBytes[1].Should().Be(15UL);
        result.RetainedBytes[6].Should().Be(27UL);
        result.ImmediateDominators[2].Should().Be((ulong?)1);
        result.ImmediateDominators[7].Should().Be((ulong?)6);
    }

    /// <summary>
    /// A subgraph reachable from several roots is attributed to no single root.
    /// </summary>
    [TestMethod]
    public void SharedSubgraphAttributedToNeitherRoot() {
        var graph = BuildGraph(
            [(1, "Root1", 5), (6, "Root2", 7), (2, "A", 10), (3, "B", 20)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1, 6],
                [3] = [2],
            });
        var roots = Roots((1, "Handle", "R1"), (6, "Handle", "R2"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes[3].Should().Be(20UL);
        result.RetainedBytes[2].Should().Be(30UL);
        result.RetainedBytes[1].Should().Be(5UL);
        result.RetainedBytes[6].Should().Be(7UL);
        result.ImmediateDominators[2].Should().BeNull();
        result.ImmediateDominators[3].Should().Be((ulong?)2);
    }

    /// <summary>
    /// Reference cycles terminate with correct sizes instead of hanging.
    /// </summary>
    [TestMethod]
    public void CycleTerminatesWithCorrectSizes() {
        var graph = BuildGraph(
            [(1, "Root", 5), (2, "A", 10), (3, "B", 20)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1, 3],
                [3] = [2],
            });
        var roots = Roots((1, "Handle", "R"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes[3].Should().Be(20UL);
        result.RetainedBytes[2].Should().Be(30UL);
        result.RetainedBytes[1].Should().Be(35UL);
        result.ImmediateDominators[2].Should().Be((ulong?)1);
        result.ImmediateDominators[3].Should().Be((ulong?)2);
    }

    /// <summary>
    /// Unreachable objects are excluded: the next collection reclaims them without action.
    /// </summary>
    [TestMethod]
    public void UnreachableExcluded() {
        var graph = BuildGraph(
            [(1, "Root", 10), (2, "A", 20), (9, "Orphan", 999)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
            });
        var roots = Roots((1, "Handle", "R"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes.ContainsKey(9).Should().BeFalse();
        result.ImmediateDominators.ContainsKey(9).Should().BeFalse();
        result.RetainedBytes[1].Should().Be(30UL);
    }

    /// <summary>
    /// Over-budget graphs degrade deterministically to shallow sums labeled approximate.
    /// </summary>
    [TestMethod]
    public void OverBudgetDegradesDeterministically() {
        var graph = BuildGraph(
            [(1, "Root", 10), (2, "A", 20), (3, "B", 30), (4, "C", 40), (5, "D", 50)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
                [3] = [2],
                [4] = [3],
                [5] = [4],
            });
        var roots = Roots((1, "Handle", "R"));
        var options = new DominatorOptions { MaxNodesForExact = 2 };

        var result = DominatorAnalysis.Compute(graph, roots, options, CancellationToken.None);

        result.IsApproximate.Should().BeTrue();
        result.ImmediateDominators.Count.Should().Be(0);
        result.RetainedBytes[1].Should().Be(10UL);
        result.RetainedBytes[2].Should().Be(20UL);
        result.RetainedBytes[3].Should().Be(30UL);
        result.RetainedBytes[4].Should().Be(40UL);
        result.RetainedBytes[5].Should().Be(50UL);
    }

    /// <summary>
    /// Truncated graphs degrade to shallow sums even when small enough to analyze.
    /// </summary>
    [TestMethod]
    public void TruncatedGraphDegradesToShallowSums() {
        var graph = BuildGraph(
            [(1, "Root", 10), (2, "A", 20)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
            },
            truncated: true);
        var roots = Roots((1, "Handle", "R"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeTrue();
        result.ImmediateDominators.Count.Should().Be(0);
        result.RetainedBytes[1].Should().Be(10UL);
        result.RetainedBytes[2].Should().Be(20UL);
    }

    /// <summary>
    /// Empty graphs return empty exact results.
    /// </summary>
    [TestMethod]
    public void EmptyGraphReturnsEmptyExact() {
        var graph = BuildGraph([], new Dictionary<ulong, ulong[]>());
        var roots = new Dictionary<ulong, RetentionRoot>();

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes.Count.Should().Be(0);
        result.ImmediateDominators.Count.Should().Be(0);
    }

    /// <summary>
    /// Invalid budgets are rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void InvalidBudgetsAreRejected() {
        var graph = BuildGraph([], new Dictionary<ulong, ulong[]>());
        var roots = new Dictionary<ulong, RetentionRoot>();

        ArgumentOutOfRangeException? caught = null;
        try {
            DominatorAnalysis.Compute(graph, roots, new DominatorOptions { MaxNodesForExact = 0 });
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    /// <summary>
    /// End to end: a live resolver report carries the retained-bytes suffix.
    /// </summary>
    [TestMethod]
    public void LiveResolverReportContainsRetainedBytes() {
        var probe = new RetentionProbe();
        probe.Payload.Length.Should().Be(1024);
        _liveRoot = probe;
        try {
#pragma warning disable S1215 // Compact the ambient heap so the bounded scan reaches the rooted probe deterministically.
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
#pragma warning restore S1215

            var resolver = new ClrMdRetentionResolver(
                minInterval: TimeSpan.Zero,
                graphOptions: new ReverseGraphBuildOptions {
                    MaxObjectsScanned = 500_000,
                    MaxNodes = 200_000,
                    MaxEdges = 500_000,
                    MaxDuration = TimeSpan.FromSeconds(30),
                });
            var result = resolver.ResolveRetainingPath(probe);
            GC.KeepAlive(_liveRoot);

            result.Should().NotBeNull();
            result.Should().Contain("RetentionProbe");
            result.Should().Contain("retainedBytes=");
        }
        finally {
            _liveRoot = null;
        }
    }

    /// <summary>
    /// Reverse edges that reference addresses missing from the node set default to zero size.
    /// </summary>
    [TestMethod]
    public void UnknownEdgeAddressesDefaultToZeroSize() {
        var graph = BuildGraph(
            [(1, "Root", 10), (2, "A", 20)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
                [3] = [2],
            });
        var roots = Roots((1, "Handle", "R"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes[1].Should().Be(30UL);
        result.RetainedBytes[2].Should().Be(20UL);
    }

    /// <summary>
    /// Retained sizes saturate instead of overflowing on gigantic shallow sizes.
    /// </summary>
    [TestMethod]
    public void RetainedSizesSaturateOnOverflow() {
        var graph = BuildGraph(
            [(1, "Root", ulong.MaxValue), (2, "A", ulong.MaxValue)],
            new Dictionary<ulong, ulong[]> {
                [2] = [1],
            });
        var roots = Roots((1, "Handle", "R"));

        var result = DominatorAnalysis.Compute(graph, roots, null, CancellationToken.None);

        result.IsApproximate.Should().BeFalse();
        result.RetainedBytes[1].Should().Be(ulong.MaxValue);
        result.RetainedBytes[2].Should().Be(ulong.MaxValue);
    }

    private static ReverseReferenceGraph BuildGraph(
        IReadOnlyList<(ulong Address, string Type, ulong Size)> nodes,
        IReadOnlyDictionary<ulong, ulong[]> reverseEdges,
        bool truncated = false) {
        var nodeMap = new Dictionary<ulong, ReferenceGraphNode>();
        foreach(var (address, type, size) in nodes) {
            nodeMap[address] = new ReferenceGraphNode(address, type, size);
        }

        var edges = new Dictionary<ulong, List<ulong>>();
        foreach(var pair in reverseEdges) {
            edges[pair.Key] = [with(pair.Value)];
        }

        return new ReverseReferenceGraph([.. nodeMap.Values], nodeMap, edges, nodeMap.Count, truncated);
    }

    private static Dictionary<ulong, RetentionRoot> Roots(params (ulong Address, string Kind, string Name)[] roots) {
        var map = new Dictionary<ulong, RetentionRoot>();
        foreach(var (address, kind, name) in roots) {
            map[address] = new RetentionRoot(address, kind, name);
        }

        return map;
    }

    /// <summary>
    /// Test-only probe type retained by a static root in live-heap tests.
    /// </summary>
    private sealed class RetentionProbe {
        /// <summary>
        /// Gets probe payload bytes so the type retains a known heap object.
        /// </summary>
        public byte[] Payload { get; } = new byte[1024];
    }
}
