# ADR 003 — On-demand ClrMD snapshotting

- **Status:** Accepted
- **Date:** 2026-12-05
- **Decision owners:** Jeninnet

## Context

Detecting that objects survive is cheap. Explaining **why** — the retention path from an object to a
GC root — requires reading the managed heap, which is expensive and can pause or distort the process
under investigation. The product must stay lightweight by default and still offer root-cause evidence
when a developer explicitly asks for it.

The `Jeninnet.MemSentinel.Core` package must not depend on ClrMD: a console app that only wants leak
counting should not download a heap-analysis stack.

## Decision

Put all ClrMD work in the optional `Jeninnet.MemSentinel.Diagnostics.ClrMD` package and make it
**on demand**:

- Deep analysis is never triggered automatically by an alert.
- A developer requests it through an explicit API or the report endpoint, with a stated goal and a
  budget.
- The analysis attaches read-only to the current process (or a provided dump), resolves the retention
  path for the requested candidates, and returns types, sizes, roots, and paths.
- Output is bounded by depth and candidate count, processed locally only, and redacted: it never
  serializes field values, request bodies, or personal data.
- Core exposes the `IRetentionPathResolver` abstraction; the ClrMD package supplies the implementation.
  Core has no compile-time or runtime dependency on ClrMD.

## Alternatives considered

| Alternative | Why not |
|---|---|
| Automatic full-heap snapshot on every alert | Unacceptable pause and memory cost; turns the watchdog into the problem. |
| Continuous `dotnet-gcdump`/dump collection | Heavy, external, and not in-process; contradicts the zero-friction boundary. |
| Embed ClrMD in Core | Forces every consumer to carry the dependency and breaks the optional-analysis boundary. |
| ETW/EventPipe traces only | Useful for flow, but do not directly produce an object-to-root retention path. |
| Read field contents by default | Leaks sensitive data and is not needed to name the retention path. |

## Consequences

- **Positive:** the core stays small and dependency-free; deep analysis is an explicit, budgeted action.
- **Positive:** privacy is the default; only type/root/path metadata is emitted.
- **Negative:** root-cause resolution is not instantaneous; the developer must ask for it, which is
  the intended product behavior.
- **Negative:** two packages and a resolver abstraction must be kept consistent; an architecture test
  enforces that Core never references ClrMD.

## Compliance

- The exact `Microsoft.Diagnostics.Runtime` version and supported TFMs are pinned centrally in
  `Directory.Packages.props`.
- An architecture test proves Core does not reference ClrMD or the analysis package.
- The resolver is exercised against the ten supported leak scenarios before it is advertised.
