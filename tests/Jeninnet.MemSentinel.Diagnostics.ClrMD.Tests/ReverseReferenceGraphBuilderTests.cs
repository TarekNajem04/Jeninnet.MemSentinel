//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for reverse reference graph builder.
/// </summary>
[TestClass]
public sealed class ReverseReferenceGraphBuilderTests {
    /// <summary>
    /// Builds reverse edges for a known object graph.
    /// </summary>
    [TestMethod]
    public void BuildFindsTargetAndReverseEdges() {
        var root = new GraphRoot {
            Child = new GraphChild {
                Leaf = new GraphLeaf()
            }
        };
        GC.KeepAlive(root);

        using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();
        var graph = ReverseReferenceGraphBuilder.Build(
            snapshot.Runtime.Heap,
            typeof(GraphLeaf).FullName!,
            new ReverseGraphBuildOptions {
                MaxObjectsScanned = 500_000,
                MaxNodes = 200_000,
                MaxEdges = 500_000,
                MaxDuration = TimeSpan.FromSeconds(30),
            });

        graph.Targets.Count.Should().BeGreaterThanOrEqualTo(1);
        var hasReverseEdgeToTarget = graph.Targets.Any(target => graph.ReverseEdges.TryGetValue(target.Address, out var referrers) && referrers.Count > 0);
        hasReverseEdgeToTarget.Should().BeTrue();
        graph.ScannedObjectCount.Should().BeGreaterThan(0);
    }

    /// <summary>
    /// Respects cancellation.
    /// </summary>
    [TestMethod]
    public void BuildHonorsCancellation() {
        using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var canceled = false;
        try {
            ReverseReferenceGraphBuilder.Build(snapshot.Runtime.Heap, typeof(GraphLeaf).FullName!, cancellationToken: cts.Token);
        }
        catch(OperationCanceledException) {
            canceled = true;
        }

        canceled.Should().BeTrue();
    }

    /// <summary>
    /// Truncates when limits are tiny.
    /// </summary>
    [TestMethod]
    public void BuildRespectsLimits() {
        var root = new GraphRoot { Child = new GraphChild { Leaf = new GraphLeaf() } };
        GC.KeepAlive(root);

        using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();
        var graph = ReverseReferenceGraphBuilder.Build(
            snapshot.Runtime.Heap,
            typeof(GraphLeaf).FullName!,
            new ReverseGraphBuildOptions {
                MaxObjectsScanned = 10,
                MaxNodes = 10,
                MaxEdges = 1,
                MaxDuration = TimeSpan.FromSeconds(30),
            });

        graph.WasTruncated.Should().BeTrue();
    }

    private sealed class GraphRoot {
        public GraphChild? Child { get; set; }
    }

    private sealed class GraphChild {
        public GraphLeaf? Leaf { get; set; }
    }

    private sealed class GraphLeaf {
        public int Value { get; set; } = 42;
    }
}
