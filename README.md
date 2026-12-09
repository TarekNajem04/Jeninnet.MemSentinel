# Jeninnet.MemSentinel

[![CI](https://img.shields.io/github/actions/workflow/status/TarekNajem04/Jeninnet.MemSentinel/ci.yml?branch=main&label=CI)](https://github.com/TarekNajem04/Jeninnet.MemSentinel/actions/workflows/ci.yml)
[![Documentation](https://img.shields.io/github/actions/workflow/status/TarekNajem04/Jeninnet.MemSentinel/docs-build.yml?branch=main&label=docs)](https://tareknajem04.github.io/Jeninnet.MemSentinel/)
[![NuGet](https://img.shields.io/nuget/vpre/Jeninnet.MemSentinel.Core?label=NuGet)](https://www.nuget.org/packages/Jeninnet.MemSentinel.Core/)
[![NuGet downloads](https://img.shields.io/nuget/dt/Jeninnet.MemSentinel.Core?label=downloads)](https://www.nuget.org/packages/Jeninnet.MemSentinel.Core/)
[![GitHub release](https://img.shields.io/github/v/release/TarekNajem04/Jeninnet.MemSentinel?include_prereleases)](https://github.com/TarekNajem04/Jeninnet.MemSentinel/releases)
[![License: MIT](https://img.shields.io/github/license/TarekNajem04/Jeninnet.MemSentinel)](LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/TarekNajem04/Jeninnet.MemSentinel)](https://github.com/TarekNajem04/Jeninnet.MemSentinel/stargazers)
[![GitHub contributors](https://img.shields.io/github/contributors/TarekNajem04/Jeninnet.MemSentinel)](https://github.com/TarekNajem04/Jeninnet.MemSentinel/graphs/contributors)

![architecture: invariants ok](badges/architecture.svg) ![target framework: net8.0/net10.0/net11.0](badges/frameworks.svg) ![API-documented projects: 9](badges/packages.svg) ![line coverage: 90.3%](badges/coverage.svg)

An in-process memory-leak and GC watchdog for .NET. It observes a running application from the inside, detects abnormal object survival and memory growth with deterministic heuristics, and (only when you ask) resolves retention paths to GC roots. It observes a running application from the inside, detects abnormal object survival and memory growth with deterministic heuristics, and (only when you ask) resolves retention paths to GC roots.

> **Status:** `v1.0.0-preview.1` published on NuGet (prerelease) and **pre-1.0**. The public API, package identities, configuration, and behavior may change between previews with **no backward-compatibility guarantee**; the surface is frozen only when `1.0.0` is released.

## Why

- **Weak-reference survival tracking** — the watchdog never keeps watched objects alive.
- **Deterministic heuristics** — same input/config/event sequence produces the same result.
- **Bounded resources** — bounded channels/queues; overflow is observable.
- **Opt-in depth** — ClrMD retention-path analysis is a separate package and on-demand.
- **Privacy by default** — reports types/sizes/roots/paths, not field values or personal data.
- **No hidden egress** — local-only by default; telemetry/exporters are opt-in.
- **Alerting flexibility** — console, JSON, `ILogger`, and Slack/Teams webhook sinks.

## Packages

| Package | Purpose |
|---|---|
| `Jeninnet.MemSentinel.Core` | Watchdog engine, weak-reference tracking, heuristics, alerts/sinks |
| `Jeninnet.MemSentinel.Diagnostics.ClrMD` | On-demand ClrMD snapshot, retention path, classifiers |
| `Jeninnet.MemSentinel.AspNetCore` | DI, request middleware, scoped-service tracking, report/dashboard/telemetry |
| `Jeninnet.MemSentinel.Blazor` | Circuit and component lifecycle tracking (opt-in) |
| `Jeninnet.MemSentinel.Hosting` | Worker loop watchdog and message-scope tracking |
| `Jeninnet.MemSentinel.Desktop` | WPF/WinForms lifecycle and GDI/USER handle tracking (Windows) |
| `Jeninnet.MemSentinel.Analyzers` | Roslyn analyzers/code fix (MEM001-MEM009) |
| `Jeninnet.MemSentinel.Testing` | Framework-agnostic memory-leak probe, snapshot diffing, traffic budgets |
| `Jeninnet.MemSentinel.Testing.MSTest` | MSTest `Should*` assertion adapter over the probe |
| `Jeninnet.MemSentinel.Maui` | MAUI page and BindingContext lifecycle tracking |

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Core
# Optional integrations
dotnet add package Jeninnet.MemSentinel.AspNetCore
dotnet add package Jeninnet.MemSentinel.Blazor
dotnet add package Jeninnet.MemSentinel.Hosting
dotnet add package Jeninnet.MemSentinel.Desktop
dotnet add package Jeninnet.MemSentinel.Diagnostics.ClrMD
dotnet add package Jeninnet.MemSentinel.Analyzers
dotnet add package Jeninnet.MemSentinel.Testing
dotnet add package Jeninnet.MemSentinel.Testing.MSTest
dotnet add package Jeninnet.MemSentinel.Maui
```

## Quick start (Core)

```csharp
using Jeninnet.MemSentinel.Core.Abstractions;
using Jeninnet.MemSentinel.Core.Engine;
using Jeninnet.MemSentinel.Core.Models;
using Jeninnet.MemSentinel.Core.Options;

var sink = new ConsoleSink();
await using var sentinel = new CoreSentinelEngine(sink, new MemSentinelOptions {
    MaxSurvivedGen2Collections = 2
});

var cache = new List<byte[]>();
for(var i = 0; i < 100; i++) {
    var buffer = new byte[64 * 1024];
    cache.Add(buffer);              // leak: retained
    sentinel.Watch(buffer, "buffer");
}

GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();

sealed class ConsoleSink : IAlertSink {
    public void Publish(MemoryAlert alert) =>
        Console.WriteLine($"[{alert.Severity}] {alert.Category}: {alert.TargetName} - {alert.Description}");
}
```

See runnable samples: [`samples/`](samples/) and [docs/samples.md](docs/samples.md).

## Supported frameworks

| Package family | Target frameworks |
|---|---|
| Core | `netstandard2.0`, `net8.0`, `net10.0`, `net11.0` |
| ClrMD, ASP.NET Core, Blazor, Hosting | `net8.0`, `net10.0`, `net11.0` |
| Desktop | `net8.0-windows`, `net10.0-windows`, `net11.0-windows` |
| Analyzers | `netstandard2.0` |
| Testing, Testing.MSTest | `net8.0`, `net10.0`, `net11.0` |
| Maui | `net11.0` (platform-neutral MAUI controls asset; device heads out of scope) |

## Documentation

- [Documentation site](https://tareknajem04.github.io/Jeninnet.MemSentinel/) — the published DocFX site (GitHub Pages, deployed on release).
- [Documentation source](docs/index.md) — the DocFX sources in this repository.

- [Architecture](docs/architecture.md)
- [API summary](docs/api.md)
- [CLI (`check`, `budget`, `analyze`)](docs/cli.md)
- [Scenarios](docs/scenarios.md)
- [Troubleshooting](docs/troubleshooting.md)
- [Samples](docs/samples.md)
- [Requirements traceability](docs/requirements.md)
- [ADRs](docs/adr/)

## Build and test

```powershell
dotnet restore
dotnet build Jeninnet.MemSentinel.slnx -c Release
dotnet test Jeninnet.MemSentinel.slnx -c Release --no-build
dotnet format Jeninnet.MemSentinel.slnx --verify-no-changes
```

Target frameworks: `Directory.Build.props` defines the standard supported runtime set in
`RuntimeTargetFrameworks` (`net8.0;net10.0;net11.0`). Projects that support exactly that set use
`<TargetFrameworks>$(RuntimeTargetFrameworks)</TargetFrameworks>`; projects that need fewer or extra
frameworks (Core's `netstandard2.0` reach, analyzers, Desktop's Windows targets, MAUI's `net11.0`,
the `net10.0` test/tool/sample lane) keep an explicit list with a comment.
`Jeninnet.MemSentinel.Architecture.Tests` fails if a project hardcodes the standard set.

## Performance baseline (measured, pre-release)

Environment: .NET 10.0.15, Windows 11, Intel Core i7-8850H, BenchmarkDotNet ShortRun + MemoryDiagnoser (Release, no debugger).

| Benchmark | Mean | Allocated |
|---|---:|---:|
| Core `Watch` (enqueue) | 226.7 ns | 88 B |
| Core Drain+Watch | 1614.5 ns | 88 B |
| Core Evaluate (no Gen2 advance) | 2.4 ns | 0 B |
| Middleware `InvokeAsync` (no scoped targets) | 55.0 ns | 0 B |
| ClrMD snapshot+graph (bounded, on-demand) | see `clrmd-baseline-report.md` | see report |

**Gate status:** middleware overhead <= 500 ns / <= 64 B per request is **met** (measured 55.0 ns / 0 B fast path, no scoped targets; ShortRun, .NET 10.0.15, Windows 11, i7-8850H). Idle background CPU is < 1% by design (event-driven listener, no polling busy loop). See `src/Jeninnet.MemSentinel.Benchmarks/baseline-report.md`.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). The `.editorconfig` is binding: zero warnings and `dotnet format --verify-no-changes` must pass.

## License

MIT — see [LICENSE](LICENSE). Copyright (c) 2026 Jeninnet.
