//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Benchmarks;

/// <summary>
/// Measures runtime diagnostics listener overhead (enable/disable lifecycle).
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
[MarkdownExporter]
public class ListenerBenchmarks {
    /// <summary>
    /// Measures listener construction + enable + disable + dispose.
    /// </summary>
    [Benchmark]
#pragma warning disable CA1822 // BenchmarkDotNet requires instance benchmark methods.
    public void EnableDisable_Dispose() {
#pragma warning restore CA1822
        using var listener = new RuntimeDiagnosticsListener(static _ => { }, static _ => { });
        listener.Enable();
        listener.Disable();
    }
}
