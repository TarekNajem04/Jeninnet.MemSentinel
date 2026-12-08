# ADR 004 — PDB source-line attribution for retention paths

- **Status:** Accepted
- **Date:** 2026-12-07
- **Decision owners:** Jeninnet

## Context

Retention paths name types, roots, and classifiers, but they never
map a segment to a source line the way Visual Studio, dotMemory, and SciTech do. `D6` therefore
scores `0.5`. The exact per-frame location is available: portable PDBs map every MethodDef token to
file and line, and the runtime ships a permissive-licensed reader for them. The mapping must stay
off the hot path (on-demand, cached, bounded) and must never throw into the host when PDBs are
absent or mismatched.

## Decision

Add two explicit package references to the optional
`Jeninnet.MemSentinel.Diagnostics.ClrMD` package only (Core stays dependency-free):

- `System.Reflection.Metadata` 10.0.15 — portable-PDB and assembly-metadata reader.
- `System.Collections.Immutable` 10.0.15 — required companion for the PDB-image overload
  (`ImmutableArray<byte>`); same vendor and version line, no independent surface used.

The versions track the oldest supported target (`net8.0`): 11.x requires `net10.0+` and was
rejected after a build warning proved it. Both packages are MIT-licensed parts of `dotnet/runtime`
(no paid key, no native dependency, no new feed).

New public surface in `Jeninnet.MemSentinel.Diagnostics.ClrMD.Symbols`:

- `SourceLocation` — validated file path plus 1-based line; renders file names only so reports
  never leak developer-machine directories.
- `PdbSourceAttributor` — static, cached (32 assemblies, 32 MB PDB cap, 256 MB assembly cap),
  never throws: `TryGetMethodSourceLocation` (exact MethodDef token),
  `TryGetFirstMethodSourceLocation` (metadata-ordered tokens), and `TryGetTypeSourceLocation`
  (TypeDef token resolved through its own metadata methods — deterministic, no heap enumeration).

`RetentionPathSegment` gains an optional `SourceLocation? Source`; `RetentionPath.Render`
appends ` (at file:line)` only when present (existing renders are byte-identical otherwise).
`ClrMdRetentionResolver` attaches locations as a best-effort post-pass inside the same snapshot;
any failure keeps the unattributed path. The report endpoint carries the string unchanged and the
dashboard renders a Retention column from the same field.

## Alternatives considered

| Alternative | Why not |
|---|---|
| `Microsoft.DiaSymReader` (Windows PDB Reader) | Native Windows-only dependency; portable PDBs plus `System.Reflection.Metadata` are cross-platform and already in the runtime closure. |
| `System.Diagnostics.StackTrace` file info | Only works for live frames on the calling thread; retention paths describe heap objects, not the current stack. |
| ClrMD `ClrType.Methods` enumeration for tokens | Unreliable ordering for attribution (heap-enumerated method lists mix defining and inherited methods); assembly `TypeDef.GetMethods` is exact metadata order. |
| No attribution (keep `D6` at `0.5`) | Leaves the documented Visual Studio / dotMemory / SciTech gap open after the retention-path investment. |

## Consequences

- **Positive:** retention paths point at files and lines; missing or mismatched PDBs degrade to the
  current text attribution instead of throwing.
- **Positive:** Core, analyzers, and host integrations gain no dependency; the feature is pay-for-use
  inside the optional ClrMD package.
- **Negative:** two centrally pinned versions to service with each .NET release (see Compliance).
- **Negative:** type-level locations are approximate (first attributed method of the type); method-level
  lookups are exact. Both facts are recorded in XML docs, not just here.

## Compliance

- Servicing follows the release refresh rule (constitution Art. 13): audit both pins against the
  supported .NET LTS servicing branches; the major tracks the oldest supported target framework.
- `TreatWarningsAsErrors` stays clean: the 11.x line was rejected precisely because its
  `buildTransitive` target warns on `net8.0`.
- Covered by `PdbSourceAttributionTests` (exact method, TypeDef, fallback, never-throws, render,
  end-to-end resolver) on `net8.0;net10.0;net11.0`.
- Architecture tests still prove Core has no ClrMD or metadata dependency; PublicAPI baselines are
  regenerated for the new `Symbols` namespace.
