# Jeninnet.MemSentinel.Diagnostics.ClrMD

Optional ClrMD-powered diagnostics for `Jeninnet.MemSentinel`.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Diagnostics.ClrMD
```

## What it provides

- `ClrMdSnapshot` — on-demand process snapshot (`TryCreateForProcess` reports failures without crashing host).
- `ReverseReferenceGraphBuilder` — bounded/cancellable reverse heap reference graph.
- `RetentionPathFinder` — shortest GC-root-to-target paths.
- `CompositeRetentionPathClassifier` — classifies event-handler/closure/async-state-machine/static-collection leaks.
- `ClrMdRetentionResolver : IRetentionPathResolver` — on-demand, rate-limited; pass to `CoreSentinelEngine`.
  Resolves `RetentionPath` segments with optional PDB source locations (` (at file:line)`) and retained
  sizes (`retainedBytes=N (exact|approximate)`) when the owning assemblies ship portable PDBs; otherwise
  renders plain type/root names.
- `DominatorAnalysis.Compute(...)` — exact immediate dominators with bottom-up retained sizes
  (`DominatorOptions` budgets; deterministic shallow-sum fallback labeled approximate).
- `ClrMdSnapshot.CreateForDumpFile(...)` / `TryCreateForDumpFile(...)` — offline `.dmp` import
  (Windows minidumps and Linux core dumps with DAC/heap memory).
- `DumpRetentionAnalyzer.Analyze(dumpPath, targetTypeName, ...)` — budgeted end-to-end dump
  analysis reusing graph/retention/classifier/attribution (`DumpAnalysisOptions` budgets); corrupt
  dumps return `null`. The documented API for the future `memsentinel analyze` verb.

## Notes

- References `Microsoft.Diagnostics.Runtime` only in this package (Core has no ClrMD dependency).
- Adds `System.Reflection.Metadata` 10.0.15 + `System.Collections.Immutable` 10.0.15 (both MIT;
  portable-PDB reader + companion; see `docs/adr/004-pdb-source-attribution.md`).
- Targets `net8.0`, `net10.0`, `net11.0`.
- Symbol/DAC resolution depends on runtime environment.

## License

MIT.
