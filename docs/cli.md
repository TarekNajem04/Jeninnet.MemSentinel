# memsentinel CLI

`memsentinel` is the unpacked console companion of the library (`src/Jeninnet.MemSentinel.Tool`,
never published as a package — see `adr/006-memsentin-cli-packaging.md`). One tool with
three verbs closes `E7` (CI static-analysis gate), `H4` (snapshot-diff leak budget), and
`H7` (general CLI) without triplicating packaging, docs, or CI wiring.

```powershell
dotnet run --project src/Jeninnet.MemSentinel.Tool -- --help
```

| Verb | Purpose | Exit codes |
|---|---|---|
| `check <path> [--format text\|json]` | Runs MEM001–MEM009 over `<path>` (a `.cs` file or a directory scanned recursively, `bin`/`obj` excluded) without building the target. | `0` clean · `2` findings · `1` usage/IO error |
| `budget <baseline> <current> [--max-new-bytes N] [--format text\|json]` | Diffs two snapshot files with a leak budget for CI. | `0` holds · `2` exceeded · `1` usage/IO error |
| `analyze <dump> [--type T ...] [--max-types N] [--snapshot-out PATH] [--format text\|json]` | Offline `.dmp` analysis: thin adapter over `DumpHeapAnalyzer` (top types or `--type` list, per-type retained bytes, sample paths, diagnoses). | `0` analyzed · `1` usage/IO error |

Options accept both `--flag value` and `--flag=value` shapes.

## `check`

The check is intentionally build-free: it parses the target's `.cs` files into a single
Roslyn compilation with framework references and runs the nine analyzer implementations
directly. Name-based rules (MEM008, MEM009) need no package references; symbol-based
rules resolve against the referenced framework assemblies.

```powershell
dotnet run --project src/Jeninnet.MemSentinel.Tool -- check src/shared/SampleFixtures/CheckTarget
```

Only `MEM*` diagnostics at warning severity or above count as findings; compiler
diagnostics are ignored. Findings sort deterministically by path, line, column, and ID,
and the JSON shape is an array of `{ id, message, path, line, column }`.

## `budget` and the snapshot format

A snapshot file is the versioned JSON contract that makes budgets stable and diffable:

```json
{
    "formatVersion": 1,
    "optionsHash": "d06747c019ecd41979f820437d09699f57db25ab6e8254fae7feabef1fac7833",
    "capturedAt": "2026-12-07T12:00:00+00:00",
    "types": [
        { "type": "SampleApp.LeakyCache", "instanceCount": 200, "shallowBytes": 13107200, "retainedBytes": 13107200, "isApproximate": false }
    ]
}
```

| Field | Meaning |
|---|---|
| `formatVersion` | Always `1`. Anything else is a usage error. |
| `optionsHash` | Opaque capture-budget identity. `analyze --snapshot-out` stamps the SHA-256 of the canonical analysis budgets; hand-written baselines must reuse the exact same string (copy it from a previous `analyze` output or from the committed sample snapshots). Budgets with different hashes are not comparable and fail with exit `1`. |
| `capturedAt` | Informational timestamp; not part of the comparison. |
| `types` | Per-type rows, sorted by type name (the store sorts on save, so files are deterministic). Duplicate names, negative counts, or empty names are usage errors. |

The comparison is deterministic: the same two files and the same `--max-new-bytes` always
produce the same verdict. Growth is the saturated sum of per-type shallow-byte increases
clamped at zero — shrinks never offset growth elsewhere, so a growing cache cannot hide
behind an unrelated shrinking buffer. New types count their full bytes as growth;
removed types are reported but never credited.

```powershell
dotnet run --project src/Jeninnet.MemSentinel.Tool -- budget snapshots/baseline.json snapshots/current.json --max-new-bytes 4096
```

The committed sample pair (`src/shared/SampleFixtures/Snapshots/`) grows by
2560 bytes; the CI workflow (`.github/workflows/snapshot-budget.yml`) gates on 4096.

## `analyze`

`analyze` adds no analysis logic: it forwards the dump and the type selection to
`DumpHeapAnalyzer.AnalyzeTypes` and renders the per-type summaries (instances, shallow
and retained bytes, approximation flag, sample path, diagnosis). `--snapshot-out`
records the same summaries as a snapshot file for later `budget` diffs. A missing,
corrupt, or unreadable dump prints an error and exits `1` — offline analysis never
throws. `.gcdump` import stays deferred per `adr/005-deferred-gcdump-import.md`.

```powershell
dotnet run --project src/Jeninnet.MemSentinel.Tool -- analyze <path-to-dump>.dmp --type SampleApp.LeakyCache --snapshot-out snapshots/analysis.json
```
