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
/// <remarks>
/// Serialized like <see cref="DumpHeapAnalyzerTests"/>: the scan walks the live suspended heap,
/// and a concurrent attach or forced GC starves it so the rooted target is missed on loaded runners.
/// </remarks>
[TestClass]
[DoNotParallelize]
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

#pragma warning disable S1215 // Compact the ambient heap so the bounded scan reaches the rooted graph deterministically.
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
#pragma warning restore S1215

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

        // Keep the graph alive past the heap walk: without a later use the JIT may collect
        // it while the snapshot machinery allocates, and the scan then finds zero targets.
        GC.KeepAlive(root);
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

#pragma warning disable S1215 // Compact the ambient heap so the bounded scan reaches the rooted graph deterministically.
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
#pragma warning restore S1215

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

        // See BuildFindsTargetAndReverseEdges: the root must stay alive past the heap walk.
        GC.KeepAlive(root);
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
