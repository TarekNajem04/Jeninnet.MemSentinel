# ADR 009 — Unity reach is out of scope (`ADR-BOUNDARY`)

- **Status:** Accepted
- **Date:** 2026-12-07
- **Decision owners:** Jeninnet

## Context

App-model reach measures: Blazor, worker, desktop, console, MAUI, and Unity. Every other
app model is shipped or planned with a buildable, testable integration. Unity is the outlier:
the repository has no Unity test matrix, and the deep-analysis path cannot attach there.
Under Article 13 a gap needs exactly one disposition; `ADR-BOUNDARY` requires the cost, the
alternative for users, and a dated revisit trigger.

## Decision

Do **not** build a Unity integration. app-model reach stays at `0.5` for the Unity subset, with this record
as its disposition.

- **Cost:** a Unity package would need a Unity runtime (Mono or IL2CPP) test project, a
  Unity-specific lifecycle model (scenes, GameObjects, MonoBehaviour), and a ClrMD story that
  does not exist: ClrMD attaches to CoreCLR/desktop CLR runtimes, not to Unity's embedding.
  Maintaining it would also mean tracking Unity editor versions and IL2CPP code stripping.
- **Alternative for users:** the Unity Profiler, dotMemory, PerfView, or dotnet-* tools profile
  Unity processes; `Jeninnet.MemSentinel` remains usable in any .NET host next to Unity
  (server tools, editors, tests), and the MAUI/desktop integrations cover the app-model shapes
  the product actually observes in-process.
- **Revisit trigger (dated):** revisit after 2027-06-30, or earlier if Unity ships a CoreCLR
  runtime whose dumps ClrMD can read and a CI-testable host exists. Until then no task claims it.

## Alternatives considered

| Alternative | Why not |
|---|---|
| Ship a Unity package with weak-reference tracking only (no ClrMD) | Still needs a Unity test matrix to claim it; a package that cannot be verified violates Article 8 (honest verification). |
| Mark the row `TASK` with an owner | No credible owner or release slot exists without the matrix above; a permanent pending task is a fake plan. |
| Score the row `0` and drop it | The app-model reach is real for every other model; `0.5` with a boundary record is the honest score. |
| Leave the row `0.5` with no record | Article 13 forbids "non-goal" without an ADR stating cost, alternative, and revisit trigger. |

## Consequences

- **Positive:** the boundary is explicit, sourced, and dated; no unverifiable package is promised.
- **Positive:** `F6`'s remaining gap is explained in the capability matrix and traceability.
- **Negative:** Unity users get no in-process watchdog from this product; the record points them to alternatives.
- **Negative:** if Unity's runtime story changes, a new task and package would be needed.

## Compliance

- app-model reach stays `0.5`; `CAPABILITY-MATRIX.md` and `TASK-TRACEABILITY.md` cite this ADR.
- No code, dependency, or CI change comes with this decision.
