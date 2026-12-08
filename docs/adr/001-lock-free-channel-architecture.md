# ADR 001 — Lock-free bounded channel architecture

- **Status:** Accepted
- **Date:** 2026-12-05
- **Decision owners:** Jeninnet

## Context

The engine observes runtime events on runtime-managed threads and publishes alerts to sinks. The
pipeline must satisfy four constraints at once:

1. **Never block the runtime or the host.** A slow sink must not stall a GC callback or a request
   thread.
2. **Never grow without bound.** A memory watchdog that leaks memory is self-defeating; a burst of
   alerts must not exhaust the heap.
3. **Stay allocation-light.** The hot path must not allocate per event on the steady state.
4. **Be observable under pressure.** Dropped observations must be counted and surfaced, not silently
   lost.

## Decision

Use `System.Threading.Channels.Channel<T>` with bounded capacity and a deliberate full mode.

- One channel per engine instance, created with `Channel.CreateBounded<MemoryAlert>`.
- The engine is the single writer; the consumer is the sink dispatcher.
- Under pressure the engine **drops the oldest** observation (`BoundedChannelFullMode.DropOldest`)
  and increments a monotonically increasing `DroppedObservations` counter that is exposed through the
  report and metrics.
- A single reader drains the channel and dispatches to isolated sinks.
- The capacity is configurable with a validated, non-zero default and a hard upper bound.

The channel is asynchronous (`ReadAllAsync`). The consumer awaits; the producer uses
`TryWrite` and never blocks. A full channel is an expected, handled state.

## Alternatives considered

| Alternative | Why not |
|---|---|
| Unbounded `Channel<T>` or `ConcurrentQueue<T>` | Violates the bounded-resource rule; a burst can exhaust memory. |
| `BlockingCollection<T>` | Blocking producer/consumer semantics can stall the runtime thread and add lock contention. |
| In-memory ring buffer with a lock | Correct but a hand-rolled lock on the hot path risks contention and is harder to reason about than a proven channel. |
| Publish synchronously to sinks | A slow or throwing sink would directly impact the host; violates isolation and non-intrusiveness. |
| Drop the **newest** observation | Loses the most recent evidence, which is usually the most relevant during an incident. |

## Consequences

- **Positive:** bounded memory, no producer blocking, observable overflow, proven BCL primitive.
- **Positive:** the single-reader design makes sink dispatch ordering and backpressure explicit.
- **Negative:** `DropOldest` can discard evidence during extreme bursts; the drop counter and metrics
  make this visible, and operators can raise capacity within the validated bound.
- **Negative:** asynchronous dispatch introduces a small scheduling delay; the default is a bounded,
  documented latency, not a correctness issue.

## Compliance

- The channel capacity is validated at configuration time and rejects non-positive values.
- A test proves that a full channel drops the oldest item and increments the drop counter.
- A test proves that a throwing sink does not stop the dispatcher or reach the host.
