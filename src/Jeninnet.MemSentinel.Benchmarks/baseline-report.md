```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.10075)
Intel Core i7-8850H CPU 2.60GHz (Max: 2.59GHz) (Coffee Lake), 1 CPU, 12 logical and 6 physical cores
Memory: 31,34 GB Total, 12,48 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean         | Error        | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |-------------:|-------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| Watch_Enqueue                   |   226.732 ns |    21.604 ns |   1.1842 ns |  1.00 |    0.00 | 0.0138 | 0.0136 |      88 B |        1.00 |
| DrainPending                    | 1,614.524 ns | 9,446.460 ns | 517.7924 ns |  7.12 |    1.98 | 0.0138 | 0.0067 |      88 B |        1.00 |
| EvaluateSurvivors_NoGen2Advance |     2.441 ns |     1.007 ns |   0.0552 ns |  0.01 |    0.00 |      - |      - |         - |        0.00 |

## Middleware + listener (2026-12-06, ShortRun, .NET 10.0.15, Windows 11, i7-8850H)

| Method | Mean | Allocated |
|---|---:|---:|
| Middleware InvokeAsync (no scoped targets) | 55.0 ns | 0 B |
| RuntimeDiagnosticsListener Enable/Disable/Dispose | (see BenchmarkDotNet artifacts) | (see artifacts) |

**Gate status (MET 2026-12-07):** target <= 500 ns and <= 64 B per request. Measured middleware fast path (no scoped targets) is 55.0 ns / 0 B (ShortRun, .NET 10.0.15, Windows 11, i7-8850H). Redesign: middleware tracks only scoped IScopedLeakWatchTarget via struct-based RequestBoundaryLeakTracker (no per-request IMemSentinel.Watch, no async state machine on sync-completed pipeline, sync-completion fast path). Previous 958.3 ns / 520 B design tracked every HttpContext via both engine and tracker. Idle CPU: listener is event-driven (no polling thread) and remains idle when no GC events are emitted (<1% idle by design; no busy loop).

**Methodology:** BenchmarkDotNet ShortRunJob, MemoryDiagnoser, Release build, no debugger. Command: dotnet run -c Release --project src/Jeninnet.MemSentinel.Benchmarks/Jeninnet.MemSentinel.Benchmarks.csproj -- --filter *MiddlewareBenchmarks*.