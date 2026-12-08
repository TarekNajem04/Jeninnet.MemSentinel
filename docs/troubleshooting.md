# Troubleshooting

## No alerts appear

- Confirm `MemSentinelOptions.Enabled` is `true` (default) and the engine is actually started (e.g. `CoreSentinelEngine` constructed, or `AddMemSentinel()` used).
- Ensure watched objects are still rooted (a real leak). If no root holds the object, GC collects it and no survival alert is emitted.
- Ensure Gen2 collections happen. In short demos, force GC (see console sample) or generate enough allocation pressure.
- Check `MaxSurvivedGen2Collections` threshold (lower = more sensitive).

## Alerts are noisy

- Increase `MaxSurvivedGen2Collections` / thresholds in `MemSentinelOptions`.
- Watch only specific targets with meaningful tags.
- Use `IAlertSink` filtering in your host.

## ASP.NET Core report/dashboard not visible

- Endpoints are opt-in and disabled by default:
  - `EnableReportEndpoint = true` + `app.MapMemSentinelReport()`
  - `EnableDashboard = true` + `app.MapMemSentinelDashboard()`
- Protect endpoints with auth/network restrictions (`RequireAuthorization()`).
- Ensure routing/middleware order matches your app (`UseRouting()`, then map endpoints).

## ClrMD snapshot fails

- `ClrMdSnapshot.TryCreateForProcess(...)` returns failure info; do not crash host.
- Snapshot attach may require OS permissions and matching DAC/runtime environment.
- Use on-demand only (critical alerts/explicit action), not hot path.

## High overhead concerns

- Use Core watch + heuristics for normal operation; enable ClrMD only on-demand.
- Keep sinks fast/non-blocking; sink exceptions are isolated but slow sinks hurt throughput.
- Use sampling/bounded windows (static collection tracker is O(1) fixed window).

## Analyzer warnings

- `MEM001`: unsubscribe event handlers in `Dispose`/`DisposeAsync` (code fix available).
- `MEM002`: do not capture scoped services in singleton registrations.
- `MEM003`: avoid capturing large locals across awaited unbounded loops.

See `docs/rules/MEM001.md`, `MEM002.md`, `MEM003.md`.

## VS Test Explorer: MSTestDiscoverer cannot load System.Collections.Immutable

Symptom: `An exception occurred while test discoverer 'MSTestDiscoverer' was loading tests.
Exception: Could not load file or assembly 'System.Collections.Immutable, Version=10.0.0.0 ...'`
for multi-targeted test projects (e.g. `Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests`).

**Root cause:** multi-targeted test projects shared one output folder. The repository default is
`AppendTargetFrameworkToOutputPath=false`, so the last built target framework overwrote the
`runtimeconfig.json` and `deps.json` of the others. Test discovery for `net8.0` then ran against a
`net11.0` dependency graph, which prunes `System.Collections.Immutable` (the shared framework provides
a newer version) even though the `net8.0` shared framework only has 8.0.0.0 while ClrMD needs 10.0.0.0.

**Fixed in this repository:**

- `Jeninnet.MemSentinel.Core.Tests` and `Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests` set
  `AppendTargetFrameworkToOutputPath=true`, so every TFM has its own `bin/<Configuration>/<TFM>`
  folder with a matching `deps.json` (verified: `dotnet test -f net8.0` passes all tests).
- `Jeninnet.MemSentinel.Architecture.Tests` (`BuildHygieneTests`) fails if any multi-targeted test
  project under `tests/` loses that setting.
- The benchmarks project no longer references `MSTest.TestFramework` (it is a BenchmarkDotNet
  console app, not a test container), so MSTest discovery does not load it.

If Test Explorer still fails on your machine:

1. Clean + rebuild the solution, then refresh Test Explorer (or reload the solution).
2. Run the affected project from the CLI, optionally pinned to one framework:
   `dotnet test tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/...csproj -c Debug -f net10.0`.
3. Ensure Visual Studio and the .NET 10/11 runtimes are up to date.
