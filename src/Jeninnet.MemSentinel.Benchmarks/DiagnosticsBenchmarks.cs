//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Benchmarks;

/// <summary>
/// Benchmarks diagnostics heuristic overhead per event/sample.
/// </summary>
[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net10_0, launchCount: 1, warmupCount: 3, iterationCount: 5)]
public class DiagnosticsBenchmarks {
    private readonly UnmanagedMemoryGrowthHeuristic _unmanaged = new();
    private readonly PinnedObjectHeuristic _pinned = new();
    private readonly StaticCollectionTracker _staticTracker = new("MyApp.Cache", "_items", 5);

    /// <summary>
    /// Measures unmanaged-growth heuristic evaluation.
    /// </summary>
    /// <returns>The evaluation result.</returns>
    [Benchmark]
    public MemoryAlert? UnmanagedHeuristicEvaluate() => _unmanaged.Evaluate(300L * 1024L * 1024L, 200L * 1024L * 1024L, 250L * 1024L * 1024L);

    /// <summary>
    /// Measures LOH fragmentation heuristic evaluation.
    /// </summary>
    /// <returns>The evaluation result.</returns>
    [Benchmark]
#pragma warning disable CA1822 // BenchmarkDotNet requires instance benchmark methods.
    public MemoryAlert? LohHeuristicEvaluate() => LohFragmentationHeuristic.Evaluate(1000, 100, 40, null);
#pragma warning restore CA1822

    /// <summary>
    /// Measures pinned-object heuristic evaluation.
    /// </summary>
    /// <returns>The evaluation result.</returns>
    [Benchmark]
    public MemoryAlert? PinnedHeuristicEvaluate() => _pinned.Evaluate(0, 1, null);

    /// <summary>
    /// Measures static-collection observe + evaluate overhead.
    /// </summary>
    /// <returns>The evaluation result.</returns>
    [Benchmark]
    public MemoryAlert? StaticCollectionObserveEvaluate() {
        _staticTracker.Observe(10, 16);
        return _staticTracker.Evaluate();
    }
}
