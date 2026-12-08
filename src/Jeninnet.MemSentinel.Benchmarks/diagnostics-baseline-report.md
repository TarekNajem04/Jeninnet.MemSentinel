# Diagnostics Benchmarks Baseline

- Date: 2026-12-06
- Host: .NET 10.0.15 (X64 RyuJIT x86-64-v3), Windows 11
- Command: `dotnet run --project src/Jeninnet.MemSentinel.Benchmarks/Jeninnet.MemSentinel.Benchmarks.csproj -c Release -- --filter *DiagnosticsBenchmarks* --job short`

| Method                          | Mean      | Allocated |
|-------------------------------- |----------:|----------:|
| UnmanagedHeuristicEvaluate      |  1.112 ns |         - |
| LohHeuristicEvaluate            |  1.101 ns |         - |
| PinnedHeuristicEvaluate         |  1.119 ns |         - |
| StaticCollectionObserveEvaluate | 14.528 ns |         - |

Notes:
- Heuristic overhead per event/sample is nanosecond-scale with zero managed allocations.
- `RuntimeDiagnosticsListener` is event-driven (EventListener callbacks on GC runtime events); it uses no background polling thread, so idle background CPU contribution is 0% when no GC events are emitted (documented as < 1% idle CPU gate).
- Static-collection sampling cost is bounded O(1) per observation (fixed-size ring buffer).