# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project
adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
Previews use `1.0.0-preview.N`, release candidates use `1.0.0-rc.N`, stable uses `1.0.0`.

> **Pre-1.0:** the product is still in development. Previews and release candidates may contain
> breaking changes to public API, package contents, configuration, or behavior; backward
> compatibility is guaranteed only from `1.0.0` onward.

## [1.0.0-preview.1] - 2026-12-09

First preview: the full in-process memory-leak and GC watchdog across ten packages.

### Added

- **Core**: `IMemSentinel`, `CoreSentinelEngine` (bounded channel, Gen2-gated evaluation, one alert per target, sink isolation, async disposal), `MemoryAlert` (severity/category/target/description/retention path), `MemSentinelOptions` (validated, bindable, runtime-togglable), heuristics (object survival, Gen2 slope, LOH fragmentation, pinned objects, unmanaged growth, static collection growth + monitor), sinks (console, JSON, `ILogger`), `WeakReferenceTracker`, `RuntimeDiagnosticsListener` (GC events over `EventSource`), `IRetentionPathResolver` contract.
- **Diagnostics.ClrMD**: on-demand process snapshots, reverse reference graph builder, shortest-path retention finder with budgets, root-kind classification, and leak classifiers (event handler, closure capture, async state machine, static collection).
- **AspNetCore**: `AddMemSentinel`/`UseMemSentinel`, zero-allocation request-boundary middleware (55 ns / 0 B fast path), request boundary tracker with 10-request survival rule, scoped captive-dependency detection with culprit naming, opt-in JSON report endpoint, opt-in embedded dashboard, opt-in BCL telemetry (`Meter`/`ActivitySource`).
- **Blazor**: opt-in circuit/component lifecycle tracking and undisposed-subscription reporting.
- **Hosting**: worker loop watchdog and message memory scope tracking.
- **Desktop (Windows)**: WPF/WinForms lifecycle trackers with ViewModel release verification and GDI/USER handle monitor.
- **Analyzers**: MEM001 (event subscription dispose, with code fix), MEM002 (captive dependency), MEM003 (async loop capture), MEM004 (undisposed local), MEM005 (async void), MEM006 (timer capture), MEM007 (static collection growth), MEM008 (per-request HttpClient), MEM009 (DbContext capture); severity and `.editorconfig` configurability, shared code fixes.
- **Testing**: framework-agnostic `MemoryLeakProbe` (weak tracking, full-collection capture, multiset snapshot diffing, allocation-traffic budgets) and the `Jeninnet.MemSentinel.Testing.MSTest` `Should*` assertion adapter.
- **Maui**: `PageLifecycleTracker`/`PageLifecycleRegistration` with weak page and BindingContext capture, forced-collection release verdict, and one alert per leaked view model; `MauiPageExtensions.TrackPage` hooks `Page.Unloaded`.
- **Incidents**: bounded alert-incident correlation per target (identity, first/last seen, count, rate per minute) in the report schema `1.1` and the dashboard, with documented least-recently-seen eviction.
- **Tooling**: `memsentinel` CLI (unpacked console exe, ADR 006) with `check` (build-free MEM001-MEM009 over sources), `budget` (deterministic snapshot diffs with a leak budget) and `analyze` (offline `.dmp` analysis over `DumpHeapAnalyzer`).
- **Scenarios**: ten deterministic end-to-end leak-scenario integration tests (unmanaged leak, async state machine, LOH fragmentation, pinned objects, closure capture, captive DI, linked CTS, static cache, event handler, Memory slice retention).
- **Samples**: Console, Web API, Blazor Server, Worker Service, WPF (leak + fixed patterns), CLI fixtures, Testing probe demo, and a trim-safe AOT smoke sample (`dotnet publish -r win-x64` clean; ClrMD documented as non-trim-safe).
- **Benchmarks**: BenchmarkDotNet suite (Watch, middleware, listener, retention analysis) with committed baseline and scheduled CI benchmarks; middleware gate met (55.0 ns / 0 B vs <=500 ns / <=64 B).
- **Docs**: root README, nine package READMEs, API/CLI/scenarios/troubleshooting/requirements/publishing/GA-readiness docs, DocFX site (build `--warningsAsErrors`, GitHub Pages on release).
- **CI/Release**: CI (Windows/Ubuntu/macOS), CodeQL (Default Setup), SonarCloud, benchmark workflow, tag-driven NuGet publish workflow (Trusted Publishing/OIDC) with all-packages verification, PR dry-run package validation, assertion-policy gate (`Jeninnet.Assertions` only).
- **Extensibility**: user-pluggable heuristic model (`ILeakHeuristicEvaluator`, `LeakEvaluationContext`) executed in isolation inside the engine.
- **Governance**: `PublicAPI.Shipped/Unshipped` baselines for all packages (reflection-generated, architecture-test enforced), dependency/layer architecture tests, release notes, SECURITY.md, SUPPORT.md, CODEOWNERS.

### Verified

- Build: 0 warnings / 0 errors; tests: full suite green; format: clean; docfx: 0 warnings.
- Package validation: all 10 packages pack with `EnablePackageValidation=true` and pass `verify-package.ps1`.
- Trimmed publish of the AOT smoke sample: clean.

[Unreleased]: https://github.com/TarekNajem04/Jeninnet.MemSentinel/compare/v1.0.0-preview.1...HEAD
[1.0.0-preview.1]: https://github.com/TarekNajem04/Jeninnet.MemSentinel/releases/tag/v1.0.0-preview.1
