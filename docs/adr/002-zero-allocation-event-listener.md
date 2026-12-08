# ADR 002 — Zero-allocation event listener

- **Status:** Accepted
- **Date:** 2026-12-05
- **Decision owners:** Jeninnet

## Context

The watchdog subscribes to runtime GC and diagnostics events. On a large service these events can be
frequent, and the observation callback runs on runtime-managed threads. Allocating per event would
create GC pressure exactly when the process is under memory pressure — the worst possible time.

## Decision

Implement observation with a `System.Diagnostics.Tracing.EventListener` subclass that:

- Filters to the small set of event sources and event IDs the watchdog needs, as early as possible.
- Reads scalar payloads directly from `EventWrittenEventArgs`; it does **not** allocate arrays,
  closures, LINQ pipelines, or strings per event on the steady state.
- Converts an event into a compact value type or reuses pooled storage before it reaches the tracking
  or heuristic layers.
- Never performs I/O, logging, or sink dispatch inside `OnEventWritten`. It only records state or
  enqueues to the bounded channel (see ADR 001).
- Is exception-safe: any failure in the callback is swallowed, counted, and surfaced, never thrown into
  the runtime.

## Alternatives considered

| Alternative | Why not |
|---|---|
| `DiagnosticSource`/`ActivitySource` as the primary source | Excellent for opt-in instrumentation, but it does not expose the same breadth of runtime GC events as `EventListener`. |
| Polling `GC.GetTotalMemory` on a timer only | Cheaper, but misses generation transitions and event-level evidence that the heuristics need. |
| Per-event `Task.Run` + string formatting | Allocates and schedules work per event; directly violates the allocation and non-intrusiveness budgets. |
| External profiler/ETW collector | Correct but heavy; contradicts the in-process, zero-friction product boundary. |
| `IObservable<T>` with LINQ operators | Convenient but allocates and hides exception and backpressure behavior. |

## Consequences

- **Positive:** near-zero steady-state allocation and no runtime stalls on the hot path.
- **Positive:** deterministic behavior; the callback only records or enqueues.
- **Negative:** writing allocation-free callbacks is harder and needs discipline; a benchmark guards
  against regressions.
- **Negative:** the event source set is bounded by what `EventListener` exposes; deeper evidence is
  handled by the optional ClrMD layer (ADR 003), not by the listener.

## Compliance

- A benchmark asserts near-zero per-event allocation on the steady state.
- A test proves the listener never throws into the runtime when a handler fails.
- Code review rejects LINQ, string interpolation, and boxing in `OnEventWritten`.
