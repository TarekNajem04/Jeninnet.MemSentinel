//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for shortest retention path finder.
/// </summary>
[TestClass]
public sealed class RetentionPathFinderTests {
    /// <summary>
    /// Returns the shortest path in root-to-target form.
    /// </summary>
    [TestMethod]
    public void FindsShortestRootToTargetPath() {
        var graph = BuildGraph();
        var roots = new Dictionary<ulong, RetentionRoot> {
            [1] = new RetentionRoot(1, "Static Field", "MyApp.Cache._items"),
        };

        var paths = RetentionPathFinder.FindShortestPaths(4, graph, roots);

        paths.Count.Should().Be(1);
        paths[0].Render().Should().Be("Static Field: MyApp.Cache._items -> System.EventHandler -> MyApp.DisplayClass -> MyApp.LeakedTarget");
        paths[0].Length.Should().Be(3);
    }

    /// <summary>
    /// Ranks multiple roots by path length.
    /// </summary>
    [TestMethod]
    public void RanksMultipleRootsByPathLength() {
        var nodes = new Dictionary<ulong, ReferenceGraphNode> {
            [10] = new ReferenceGraphNode(10, "Target", 24),
            [20] = new ReferenceGraphNode(20, "Mid", 24),
            [1] = new ReferenceGraphNode(1, "RootNear", 0),
            [2] = new ReferenceGraphNode(2, "RootFar", 0),
            [30] = new ReferenceGraphNode(30, "FarMid", 24),
        };
        var edges = new Dictionary<ulong, List<ulong>> {
            [10] = [20, 30], // target referenced by Mid and FarMid
            [20] = [1],       // Mid referenced by RootNear
            [30] = [2],       // FarMid referenced by RootFar (same length here)
        };
        // Make far path longer: RootFar -> Extra -> FarMid -> Target
        nodes[31] = new ReferenceGraphNode(31, "Extra", 24);
        edges[30] = [31];
        edges[31] = [2];

        var graph = new ReverseReferenceGraph(
            [nodes[10]],
            nodes,
            edges,
            scannedObjectCount: 5,
            wasTruncated: false);

        var roots = new Dictionary<ulong, RetentionRoot> {
            [1] = new RetentionRoot(1, "Handle", "Near"),
            [2] = new RetentionRoot(2, "Handle", "Far"),
        };

        var paths = RetentionPathFinder.FindShortestPaths(10, graph, roots, new RetentionPathFinderOptions { MaxPaths = 3 });

        paths.Count.Should().Be(2);
        paths[0].Render().Should().Be("Handle: Near -> Mid -> Target");
        paths[1].Render().Should().Be("Handle: Far -> Extra -> FarMid -> Target");
        (paths[0].Length < paths[1].Length).Should().BeTrue();
    }

    /// <summary>
    /// Respects limits and cancellation safely.
    /// </summary>
    [TestMethod]
    public void RespectsLimitsAndCancellation() {
        var graph = BuildGraph();
        var roots = new Dictionary<ulong, RetentionRoot> {
            [1] = new RetentionRoot(1, "Static Field", "MyApp.Cache._items"),
        };

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var canceled = false;
        try {
            RetentionPathFinder.FindShortestPaths(4, graph, roots, cancellationToken: cts.Token);
        }
        catch(OperationCanceledException) {
            canceled = true;
        }

        canceled.Should().BeTrue();

        var limited = RetentionPathFinder.FindShortestPaths(
            4,
            graph,
            roots,
            new RetentionPathFinderOptions { MaxVisitedNodes = 1, MaxPaths = 1, MaxDuration = TimeSpan.FromSeconds(5) });

        limited.Count.Should().Be(0);
    }

    /// <summary>
    /// Returns empty when no root is reachable.
    /// </summary>
    [TestMethod]
    public void ReturnsEmptyWhenNoRootReachable() {
        var graph = BuildGraph();
        var roots = new Dictionary<ulong, RetentionRoot>();

        var paths = RetentionPathFinder.FindShortestPaths(4, graph, roots);

        paths.Count.Should().Be(0);
    }

    /// <summary>
    /// Addresses missing from the node set (dropped by budgets) render as hex instead of crashing.
    /// </summary>
    [TestMethod]
    public void MissingNodeAddressesRenderAsHex() {
        var nodes = new Dictionary<ulong, ReferenceGraphNode> {
            [10] = new ReferenceGraphNode(10, "Target", 24),
            [20] = new ReferenceGraphNode(20, "Mid", 24),
            [1] = new ReferenceGraphNode(1, "RootNear", 0),
        };
        var edges = new Dictionary<ulong, List<ulong>> {
            [10] = [30],
            [30] = [1],
        };
        var graph = new ReverseReferenceGraph(
            [nodes[10]],
            nodes,
            edges,
            scannedObjectCount: 2,
            wasTruncated: true);

        var roots = new Dictionary<ulong, RetentionRoot> {
            [1] = new RetentionRoot(1, "Handle", "Near"),
        };

        var paths = RetentionPathFinder.FindShortestPaths(10, graph, roots);

        paths.Count.Should().Be(1);
        paths[0].Render().Should().Be("Handle: Near -> 0x1e -> Target");
    }

    /// <summary>
    /// A target that is itself a root resolves to a single segment without scanning.
    /// </summary>
    [TestMethod]
    public void SelfRootedTargetReturnsSingleSegment() {
        var graph = BuildGraph();
        var roots = new Dictionary<ulong, RetentionRoot> {
            [4] = new RetentionRoot(4, "Handle", "Target"),
        };

        var paths = RetentionPathFinder.FindShortestPaths(4, graph, roots);

        paths.Count.Should().Be(1);
        paths[0].Length.Should().Be(0);
        paths[0].Render().Should().Be("Handle: Target");
    }

    private static ReverseReferenceGraph BuildGraph() {
        var nodes = new Dictionary<ulong, ReferenceGraphNode> {
            [1] = new ReferenceGraphNode(1, "RootType", 0),
            [2] = new ReferenceGraphNode(2, "System.EventHandler", 32),
            [3] = new ReferenceGraphNode(3, "MyApp.DisplayClass", 32),
            [4] = new ReferenceGraphNode(4, "MyApp.LeakedTarget", 64),
        };
        var edges = new Dictionary<ulong, List<ulong>> {
            [4] = [3],
            [3] = [2],
            [2] = [1],
        };
        return new ReverseReferenceGraph([nodes[4]], nodes, edges, 4, false);
    }
}
