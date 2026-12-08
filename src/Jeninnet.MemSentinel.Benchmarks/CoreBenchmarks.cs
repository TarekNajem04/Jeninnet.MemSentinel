//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Benchmarks;

/// <summary>
/// Measures the core Watch/enqueue/evaluation hot paths.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
[MarkdownExporter]
[JsonExporterAttribute.Full]
#pragma warning disable CA1001 // Disposed in GlobalCleanup.
public class CoreBenchmarks {
#pragma warning restore CA1001
    private CoreSentinelEngine _engine = null!;
    private object _target = null!;
    private int _gen2;

    /// <summary>
    /// Sets up the engine and pre-populated state.
    /// </summary>
    [GlobalSetup]
    public void Setup() {
        _engine = new CoreSentinelEngine(new NoopSink(), new MemSentinelOptions(), startMonitoringLoop: false);
        _target = new object();
        _gen2 = GC.CollectionCount(2);
        for(var i = 0; i < 100; i++) {
            _engine.Watch(new object(), "warmup");
        }

        _engine.DrainPending();
    }

    /// <summary>
    /// Cleans up engine resources.
    /// </summary>
    [GlobalCleanup]
    public async Task CleanupAsync() => await _engine.DisposeAsync();

    /// <summary>
    /// Measures Watch (enqueue path) cost.
    /// </summary>
    [Benchmark(Baseline = true)]
    public void Watch_Enqueue() => _engine.Watch(_target, "bench");

    /// <summary>
    /// Measures draining pending registrations into the active list.
    /// </summary>
    [Benchmark]
    public int DrainPending() {
        _engine.Watch(_target, "bench");
        return _engine.DrainPending();
    }

    /// <summary>
    /// Measures survivor evaluation when Gen2 has not advanced.
    /// </summary>
    [Benchmark]
    public int EvaluateSurvivors_NoGen2Advance() => _engine.EvaluateSurvivors(_gen2);

    private sealed class NoopSink : IAlertSink {
        public void Publish(MemoryAlert alert) {
        }
    }
}
