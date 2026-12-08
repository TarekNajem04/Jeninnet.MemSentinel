//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Benchmarks;

/// <summary>
/// On-demand ClrMD snapshot/traversal cost (separate from steady-state overhead).
/// </summary>
[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net10_0, launchCount: 1, warmupCount: 1, iterationCount: 3)]
public class ClrMdOnDemandBenchmarks {
    /// <summary>
    /// Measures snapshot + bounded graph build cost.
    /// </summary>
    /// <returns>Scanned object count.</returns>
    [Benchmark(Description = "Snapshot+Graph build (bounded, on-demand)")]
#pragma warning disable CA1822 // BenchmarkDotNet requires instance benchmark methods.
    public int SnapshotAndBuildGraph() {
        using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();
        var graph = ReverseReferenceGraphBuilder.Build(
            snapshot.Runtime.Heap,
            typeof(string).FullName!,
            new ReverseGraphBuildOptions {
                MaxObjectsScanned = 50_000,
                MaxNodes = 20_000,
                MaxEdges = 50_000,
                MaxDuration = TimeSpan.FromSeconds(5),
            });
        return graph.ScannedObjectCount;
    }
#pragma warning restore CA1822
}
