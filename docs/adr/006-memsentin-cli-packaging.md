# ADR 006 — memsentinel CLI packaging: unpacked console exe

- **Status:** Accepted
- **Date:** 2026-12-07
- **Decision owners:** Jeninnet

## Context

`E7` needs a CI static-analysis gate, `H4` a snapshot-diff leak budget, and `H7` a general
CLI for capture, analysis, and checks. One tool with three verbs (`check`, `budget`,
`analyze`) closes all three. The remaining question is packaging: ship `memsentinel` as
a .NET global tool (`dotnet tool install`) or as a plain console exe run from source.

Constraints from the constitution and the task plan:

- Preview.1 publishes no packages at all — the terminal publish task owns the
  only release action, and no earlier task may tag, push, or publish.
- The tool references `Jeninnet.MemSentinel.Diagnostics.ClrMD`, which carries the
  platform-specific ClrMD DAC/heap surface; a global tool package would inherit that
  matrix on day one.
- A global tool needs a tool manifest story, shell-path setup, version-update mechanics,
  and package-validation baselines — new packaging surface for a CI helper.

## Decision

Ship `memsentinel` as an **unpacked console exe** (`src/Jeninnet.MemSentinel.Tool`,
`OutputType=Exe`, `TargetFramework=net10.0`, `IsPackable=false` — the same shape as the
`samples/` projects):

- Invoked as `dotnet run --project src/Jeninnet.MemSentinel.Tool -- <verb> ...` from
  a source checkout, and as the built `Jeninnet.MemSentinel.Tool.dll`/`exe` in CI.
- No `PackageId`, no tool manifest, no NuGet metadata, no publish pipeline.
- No new package dependencies: `Microsoft.CodeAnalysis.CSharp` (already centrally
  pinned for the analyzer tests) plus project references to the Analyzers and ClrMD
  projects.

Unity reach still needs an ADR number: this record takes `006`, so the
planned Unity out-of-scope record moves to `007`.

## Alternatives considered

| Alternative | Why not |
|---|---|
| .NET global tool package | Requires a publishable package identity, tool-manifest docs, and a version/update story during a preview that publishes nothing; inherits the ClrMD platform matrix into the install surface. Revisit only if the CLI leaves the repo (post-1.0, separate decision). |
| `dotnet tool run` local manifest | Same packaging cost as a global tool with less discovery; no consumer asked for it. |
| Library API instead of a CLI | `E7`/`H4` are CI process boundaries — a gate needs an exit code, not a method call. The library surface stays unchanged. |
| One script per verb | Triplicates argument parsing, exit codes, JSON output, and CI wiring; the single-tool shape keeps the three verbs consistent. |

## Consequences

- **Positive:** zero new packaging surface; the tool builds and runs on every CI lane
  with the pinned SDK; `IsPackable=false` keeps `dotnet pack` and package validation
  untouched.
- **Positive:** exit codes (`0` pass, `2` findings, `1` usage error) are stable CI
  contracts covered by `tests/Jeninnet.MemSentinel.Tool.Tests`.
- **Negative:** no `dotnet tool install` story — users run from source until a later
  release decides otherwise (explicit revisit trigger, not silent scope creep).
- **Negative:** `net10.0`-only (the test/CI lane); older runtimes use the library
  packages, not the CLI.

## Compliance

- `IsPackable=false`, no versions in the project file (CPM owns them), no new package.
- The tool and its tests join `Jeninnet.MemSentinel.slnx`; CI builds them and runs the
  `snapshot-budget.yml` gate against the committed sample snapshots.
- Revisit triggers: a post-1.0 decision to distribute the CLI outside the repo, or
  demand for a runnable tool on runtimes older than net10.
