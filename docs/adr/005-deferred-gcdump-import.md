# ADR 005 — Deferred .gcdump import (follow-up task, post-preview.1)

- **Status:** Accepted
- **Date:** 2026-12-07
- **Decision owners:** Jeninnet

## Context

External dump import is needed. This preview ships `.dmp` import with zero new runtime dependencies
(ClrMD `DataTarget.LoadDump` feeds the existing reverse graph, retention path, classifier, and PDB
attribution pipeline). `.gcdump` is a different format and a different cost: the lightweight,
heap-only EventPipe snapshot that every deep peer opens, readable offline only through
`Microsoft.Diagnostics.Tracing.TraceEvent` (new dependency) with a different traversal model
(GCDump object graph, not a ClrMD heap). Per Article 9 and Article 13, this record decides the
`.gcdump` half instead of silently dropping it.

## Decision

Defer `.gcdump` import to a post-`1.0.0-preview.1` follow-up task (disposition `TASK`, owned by the
post-preview.1 board when created — not by a task file in this release). The `D8` row stays at
`0.5`: `.dmp` shipped, `.gcdump` planned.

- **Dependency:** `Microsoft.Diagnostics.Tracing.TraceEvent` (MIT, confirmed via NuGet registry;
  latest stable `4.0.2` at decision time). It is the established offline reader for the format
  (the same surface PerfView and `dotnet-gcdump` converters build on).
- **Cost:** one more centrally pinned major (serviced with each .NET release); a large API surface
  for a single reader; an adapter from the GCDump graph to the existing finder/classifier pipeline
  (or a parallel traversal if the models do not line up) — roughly one full task of work with a
  real `.gcdump` fixture in tests.
- **Value:** heap-only snapshots are megabytes instead of hundreds of megabytes and are safe to
  collect in production through EventPipe; `dotnet-gcdump` already produces them, so users would
  bring their own files.
- **Non-goals for the follow-up:** live EventPipe collection (out of product boundary — the
  watchdog is in-process observation, not a diagnostics agent) and `.gdump`/legacy formats.

## Alternatives considered

| Alternative | Why not |
|---|---|
| Ship `.gcdump` with `.dmp` import | Doubles the task (new dependency, new traversal model, new fixtures) and breaks the small-green-steps rule; preview.1 scope is fixed. |
| `ADR-BOUNDARY` (never build) | Premature: the value is real (all deep peers open `.gcdump`), the cost is bounded and understood, and the adapter reuses the existing pipeline. A boundary would need stronger evidence than scope timing. |
| Parse `.gcdump` without TraceEvent | Reimplements a versioned binary format the ecosystem already reads; supply-chain and maintenance cost far exceeds one MIT pin. |

## Consequences

- **Positive:** preview.1 ships `.dmp` now with no new runtime surface; the `.gcdump` decision is
  recorded, owned, and revisit-triggered instead of lost.
- **Positive:** the `memsentinel analyze` verb already routes through
  `DumpRetentionAnalyzer.Analyze`; the follow-up extends that adapter, it does not redesign it.
- **Negative:** `D8` stays `0.5` until the follow-up lands; users with `.gcdump`-only workflows
  convert via `dotnet-gcdump`/PerfView meanwhile.

## Compliance

- No code or dependency change lands with this ADR; the build, tests, format, and DocFX gates are
  unaffected (verified with the dump-import closeout).
- Revisit triggers: user demand for production-safe snapshots, a `D8` `0.5 → 1` push, or a
  TraceEvent servicing window that makes the pin cheap.
- Follow-up acceptance (for the post-preview.1 task author): CPM pin with servicing note, GCDump
  graph adapter reusing the finder/classifiers, tests over a committed `.gcdump` fixture plus a
  corrupt-file graceful-degradation test, `D8` to `1`, and this ADR superseded by the task evidence.
