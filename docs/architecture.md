# Architecture

`Jeninnet.MemSentinel` is an in-process memory-leak and GC watchdog for .NET. It observes a running
application from the inside, detects abnormal object survival and memory growth with deterministic
heuristics, and — only on request — resolves the retention path to a GC root with ClrMD.

This page is the public architectural summary. Binding decisions live in [Architecture Decision Records](adr/001-lock-free-channel-architecture.md); the
supreme engineering rules live in the repository constitution.

## Four layers

```text
┌──────────────────────────────────────────────────────────────┐
│ 1. Observation   GC counters, EventListener, runtime metrics  │
├──────────────────────────────────────────────────────────────┤
│ 2. Tracking      weak references, generation survival counts  │
├──────────────────────────────────────────────────────────────┤
│ 3. Heuristics    leak rules, severity, bounded alert channel  │
├──────────────────────────────────────────────────────────────┤
│ 4. Deep analysis optional ClrMD retention path and roots      │
└──────────────────────────────────────────────────────────────┘
```

### 1. Observation

The watchdog listens to runtime signals rather than sampling the heap continuously:

- `System.Diagnostics.Tracing.EventListener` for GC and runtime events, with minimal allocation.
- `GC.GetGCMemoryInfo`, `GC.GetTotalMemory`, and collection counts for posture.
- `System.Diagnostics.Metrics` and `ActivitySource` for export to Prometheus, Grafana, and
  OpenTelemetry — without a hard dependency in the core.

Observation is always bounded: every queue and buffer has a hard maximum, and the engine drops the
oldest observation under pressure while exposing the drop count.

### 2. Tracking

`Watch(target, tag, maxSurvivedGen2Collections)` registers a target through a weak reference. The
tracker records how many Gen2 collections an object survives without keeping it alive. The watchdog
must never be the reason a target survives.

### 3. Heuristics

Each heuristic consumes the observed state and emits a `MemoryAlert` with a severity and a category.
Heuristics are deterministic for a given input, configuration, and runtime event sequence. Results are
published through a bounded channel to isolated sinks; a sink that throws never tears down the host.
Applications can plug in domain-specific heuristics through `ILeakHeuristicEvaluator` and
`MemSentinelOptions.AddHeuristic(...)`; they run on the same evaluation path with the same budgets and
their failures are isolated.

### 4. Deep analysis

Retention paths and reference graphs require ClrMD and live in the optional
`Jeninnet.MemSentinel.Diagnostics.ClrMD` package. Deep analysis is opt-in, budgeted, and never runs on
every alert. By default it names types, sizes, roots, and paths; it does not dump field values or
personal data.

## Packages

| Package | Responsibility | Depends on Core |
|---|---|---|
| `Jeninnet.MemSentinel.Core` | Contracts, models, engine, tracker, heuristics, sinks | — |
| `Jeninnet.MemSentinel.Diagnostics.ClrMD` | Retention path and reference graph | Yes |
| `Jeninnet.MemSentinel.AspNetCore` | DI, request middleware, scoped-service tracking | Yes |
| `Jeninnet.MemSentinel.Blazor` | Circuit and component lifecycle tracking | Yes |
| `Jeninnet.MemSentinel.Hosting` | Background worker and message-scope watchdog | Yes |
| `Jeninnet.MemSentinel.Desktop` | WPF, WinForms, and handle tracking | Yes |
| `Jeninnet.MemSentinel.Analyzers` | Compile-time diagnostics and code fixes | No |
| `Jeninnet.MemSentinel.Testing` | Memory-leak probe and snapshot diffing for tests | Yes |
| `Jeninnet.MemSentinel.Testing.MSTest` | MSTest assertion adapter over the probe | Via Testing |
| `Jeninnet.MemSentinel.Maui` | MAUI page and BindingContext lifecycle tracking | Yes |

The dependency direction is one-way and acyclic. Core has no ClrMD, ASP.NET Core, Blazor, hosting,
desktop, or analyzer dependency. Integrations do not reference one another unless an approved ADR
records the edge.

## Threading and reliability

- All callbacks, sinks, and exporters are isolated. Exceptions are captured and reported, never thrown
  into the host.
- Shared state is documented as thread-safe or not thread-safe.
- `async` code uses `ConfigureAwait(false)` unless a host context is explicitly required.
- Disposal is deterministic and idempotent: timers, channels, subscriptions, and native handles are
  released.

## Resource budget

- ≤ 1.5% CPU on the supported baseline workload.
- Near-zero steady-state allocation on hot paths.
- Every queue is bounded; overflow is observable.
- No `Task.Run` per event, no unbounded `ConcurrentQueue`, no lock around user callbacks, no blocking
  wait on an async operation.

Performance claims require a committed, reproducible benchmark.

## Decisions

- [ADR 001 — Lock-free bounded channel architecture](adr/001-lock-free-channel-architecture.md)
- [ADR 002 — Zero-allocation event listener](adr/002-zero-allocation-event-listener.md)
- [ADR 003 — On-demand ClrMD snapshotting](adr/003-on-demand-clrmd-snapshotting.md)
