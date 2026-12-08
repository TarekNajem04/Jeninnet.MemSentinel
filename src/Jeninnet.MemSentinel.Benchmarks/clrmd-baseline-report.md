# ClrMD On-Demand Benchmarks Baseline

- Date: 2026-12-06
- Host: .NET 10.0.15 (X64 RyuJIT x86-64-v3), Windows 11
- Command: `dotnet run --project src/Jeninnet.MemSentinel.Benchmarks/Jeninnet.MemSentinel.Benchmarks.csproj -c Release -- --filter *ClrMdOnDemandBenchmarks*`

| Method                                      | Mean     | Allocated | Notes |
|-------------------------------------------- |---------:|----------:|------|
| Snapshot+Graph build (bounded, on-demand)   | 228.5 ms |  10.58 MB | Bounded: MaxObjectsScanned=50,000, MaxNodes=20,000, MaxEdges=50,000, MaxDuration=5s |

Notes:
- This is **on-demand** diagnostic cost only (triggered by critical alert / explicit request), not steady-state overhead.
- Steady-state overhead remains event-driven (RuntimeDiagnosticsListener) / polling watchdog as measured in Core/Diagnostics baselines.
- Cost scales with heap size and scan limits. Bounds (object/edge/node/time caps) keep worst-case bounded; timeout/cancellation abort safely.
- Snapshot creation is process-size dependent; measurements should be re-run on representative workloads before release claims.