# Roadmap

This is the public delivery plan for Jeninnet.MemSentinel. It is organized by **release**, not by
feature. Each release lists what shipped, what remains open, and what moved to a later version.

Legend: **MUST** ships with the release; **SHOULD** is planned but can move at the scope gate;
**LATER** is intentionally deferred. Status values are `Shipped`, `Open`, `Planned`, `Deferred`,
and `Not planned`.

## Release principles

- **SemVer.** Previews use `1.0.0-preview.N`, release candidates use `1.0.0-rc.N`, stable uses
  `1.0.0`; additive features use minor versions; breaking changes require a major version.
- **Pre-1.0 stability.** The product is still in development before `1.0.0`: previews and release
  candidates may change or remove public API, package contents, configuration, and behavior
  without a deprecation cycle. Backward compatibility is guaranteed only from `1.0.0` onward.
- **One product version.** `Directory.Build.props` owns the single solution-wide `<Version>`;
  package projects must not declare their own version. `AssemblyVersion`/`FileVersion` stay numeric.
- **One public API baseline per package.** A surface change is never silent.
- **Packages, samples, docs, AOT, and security are release gates**, not afterthoughts.
- **No dependency without a written reason.** BCL and approved `Microsoft.Extensions.*` packages
  come first; new dependencies need an ADR.
- **No public artifact links to an internal, unpublished document.**
- **Preview and RC counts are not fixed.** Additional `preview.N` or `rc.N` releases can be cut
  when feedback or release-gate evidence requires another pass.

## Status at a glance

| Release line | Status | Scope |
|---|---|---|
| `1.0.0-preview.1` | **In progress (target — nothing shipped yet)** | Everything below: the full watchdog (core, ClrMD, analyzers, integrations, scenarios, samples, benchmarks, docs, pipeline) **plus** the growth board: webhook sink, allocation sampling, PDB source lines, dump import, dominators, MEM004–MEM009, CLI, testing package, MAUI, plugin heuristics, incident correlation, publish |
| `1.0.0-preview.2` | **Planned (starts after preview.1 ships)** | Scope opens after `1.0.0-preview.1` is published; not defined yet |
| `1.0.0-rc.1` … `rc.N` | **Conditional** | Release-candidate hardening; release-blocking fixes only |
| `1.0.0` | **Planned** | First stable release |
| Post-1.0 candidates | **Deferred / demand-driven** | Optional features that are not committed |
| Explicit exclusions | **Not planned** | Unity support (no test matrix; ClrMD cannot attach — see `docs/adr/009-unity-out-of-scope.md`) |

## 1.0.0-preview.1 — In progress (MUST: everything below)

- [x] **Core watchdog** — weak-reference tracking, Gen2-gated engine, `MemoryAlert`, validated options, six heuristic families, isolated sinks.
- [x] **ClrMD diagnostics** — on-demand snapshots, reverse graph, retention paths, five classifiers.
- [x] **Analyzers** — MEM001 (with code fix), MEM002, MEM003 with severity configurability.
- [x] **Integrations** — ASP.NET Core middleware + report/dashboard/telemetry, Blazor circuits, Hosting workers, Desktop lifecycle + handles.
- [x] **Scenario suite** — ten deterministic leak-scenario integration tests.
- [x] **Samples** — Console, Web API, Blazor Server, Worker Service, WPF, AOT smoke (leak + fixed patterns).
- [x] **Benchmarks** — suite + committed baseline + CI; middleware gate met (55.0 ns / 0 B).
- [x] **Docs & site** — README, package READMEs, guides, DocFX with zero warnings.
- [x] **CI/Release** — multi-OS CI, CodeQL (Default Setup), Sonar, benchmark/publish/validate workflows, assertion-policy gate.
- [x] **Governance** — PublicAPI baselines + architecture tests, release notes, SECURITY/SUPPORT/CODEOWNERS.
- [ ] **Growth (same preview)** — WebhookAlertSink (FR-06); allocation sampling with call stacks; PDB source-line attribution; `.dmp` import (+`.gcdump` ADR); retained size + dominators; MEM004–MEM009 (IDisposable, async void, timer, static, HttpClient, DbContext); `memsentinel` CLI (`check`/`budget`/`analyze`); `Jeninnet.MemSentinel.Testing` package; MAUI tracking (+ Unity ADR-BOUNDARY); pluggable `ILeakHeuristic` execution point; alert incident correlation. Publication is the last step of the preview.

## Supported leak scenarios

1. Unmanaged memory growth
2. Event-handler retention
3. Large Object Heap fragmentation
4. Pinned object retention
5. Closure capture
6. Captive dependency in ASP.NET Core
7. `CancellationTokenSource` accumulation
8. Static collection growth
9. `MulticastDelegate` retention
10. `ReadOnlyMemory<T>` slice retention

A scenario is only advertised once it has a deterministic test and, where relevant, a runnable sample.
