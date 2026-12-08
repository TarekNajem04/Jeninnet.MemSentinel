# ADR 007 — Two Testing packages: framework-agnostic probe + MSTest adapter

- **Status:** Accepted
- **Date:** 2026-12-07
- **Decision owners:** Jeninnet

## Context

`H3` scores `0`: dotMemory Unit proves that memory assertions are a real developer need, and the
repository ships none. The Assertions-family pattern used by the sibling projects separates a
framework-agnostic core from per-runner adapters, so consumers are never forced into one test
framework. Two new package identities are a public-surface decision and therefore need this record.

Constraints:

- The probe must never keep a tracked object alive (the same weak-reference rule as the engine).
- The core must not reference any test framework (Article 4: library first; Article 9: minimal
  dependencies).
- The adapter must fail as an assertion, not as an error, so Test Explorer reports the leak message.
- Versions stay in `Directory.Packages.props`; no floating dependencies.

## Decision

Ship two packages:

| Package | Responsibility | Dependencies |
|---|---|---|
| `Jeninnet.MemSentinel.Testing` | `MemoryLeakProbe` (weak tracking, full-collection capture), `MemorySnapshot`/`MemorySnapshotDiff`/`LeakedObject` (multiset diffing, deterministic rendering), `MemoryTraffic` (allocated bytes + heap deltas), `MemoryProbeOptions` | `Jeninnet.MemSentinel.Core` (reuses `WeakReferenceTracker`; no test framework) |
| `Jeninnet.MemSentinel.Testing.MSTest` | `MemoryAssertions` extension methods: `ShouldNotHaveLeaked`, `ShouldHaveLeaked`, `ShouldNotExceedTraffic`, `ShouldNotHaveGrownSince` | `Jeninnet.MemSentinel.Testing` + `MSTest.TestFramework` |

Both target `net8.0;net10.0;net11.0`:

- Test-time assertions execute inside a test host, and every supported .NET test host is a current
  runtime; there is no `netstandard2.0` test host to serve. This is the "fewer frameworks when the
  host requires it" clause of the constitution's baseline, applied in the other direction: no
  framework is claimed that no test host uses.
- The probe uses `GC.GetTotalAllocatedBytes`, `GC.CollectionCount`, and `ArgumentNullException.ThrowIfNull`,
  which exist on all three targets, keeping the code free of `#if` guards.

## Alternatives considered

| Alternative | Why not |
|---|---|
| One package with an MSTest reference in it | Forces MSTest on xUnit/NUnit consumers and violates the framework-agnostic rule; the adapter split is the proven family pattern. |
| One framework-agnostic package only | Leaves every consumer writing its own throw-or-fail glue; the acceptance criterion names `Should*` entry points. |
| Depend on `Jeninnet.Assertions` for the core | Couples the probe to a third-party assertion surface and its versioning; the probe's needs (weak refs, GC counters) are BCL-only plus the Core tracker. |
| `netstandard2.0` for the core | No test host runs on netstandard2.0; the extra target would require `#if` fallbacks for modern GC counters and would never be exercised. |
| Reimplement weak tracking in the Testing package | Duplicates `WeakReferenceTracker` (Article 3: duplicate behavior is a defect). |

## Consequences

- **Positive:** any runner can consume the probe; MSTest users get one-line assertions.
- **Positive:** the probe reuses the engine's weak-reference tracker, so it can never be the leak.
- **Negative:** two package identities to version and document; the adapter must track MSTest major versions via CPM.
- **Negative:** a new public surface (probe, snapshots, traffic, assertions) that must stay documented and tested.

## Compliance

- Both projects carry `PublicAPI` baselines, package READMEs, XML docs, and DocFX metadata.
- `tests/Jeninnet.MemSentinel.Testing.Tests` proves the assertions pass on a fixed pattern and fail on
  a real leak (never assertion-free).
- `samples/Jeninnet.MemSentinel.Sample.Testing` demonstrates the framework-agnostic core from a
  console app, proving the no-test-framework property.
- The publish/validate workflows name both new packages; nothing is published by this task.
