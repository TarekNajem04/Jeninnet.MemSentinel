# API reference (summary)

This is a practical API map for the shipped (in-development) packages. For full signatures, see XML docs in source.

## Core (`Jeninnet.MemSentinel.Core`)

### Watchdog

```csharp
using Jeninnet.MemSentinel.Core.Engine;
using Jeninnet.MemSentinel.Core.Options;

await using var sentinel = new CoreSentinelEngine(sink, new MemSentinelOptions {
    Enabled = true,
    MaxSurvivedGen2Collections = 2
});

sentinel.Watch(target, tag: "my-object", maxSurvivedGen2Collections: 2);
```

- `IMemSentinel.Watch(object target, string? tag = null, int? maxSurvivedGen2Collections = null)` — an omitted threshold resolves `MemSentinelOptions.MaxSurvivedGen2Collections`.
- `CoreSentinelEngine(IAlertSink sink, MemSentinelOptions? options = null, IRetentionPathResolver? retentionPathResolver = null, Func<bool>? isEnabled = null)` — starts monitoring loop. `isEnabled` is an optional live pause predicate consulted on every watch and monitor iteration (host-supplied, isolated if it throws).
- `CoreSentinelEngine` implements `IMemSentinel` and `IAsyncDisposable`; `DroppedEntries` counts active entries dropped at the `MaxActiveEntries` cap.

### Alerts / sinks

- `MemoryAlert` — immutable: `Timestamp`, `Severity` (`LeakSeverity`), `Category` (`LeakCategory`), `TargetName`, `Description`, `RetentionPath?`.
- `IAlertSink.Publish(MemoryAlert alert)` — implement to receive alerts (console, logger, store, telemetry).
- `WebhookAlertSink(Uri endpoint, WebhookSinkOptions? options = null)` — posts a `{"text": ...}` JSON document to Slack/Teams incoming webhooks on a bounded background queue; never blocks or throws into the host.

### Diagnostics

- `RuntimeDiagnosticsListener` — GC end/heap-stats events plus opt-in sampled allocations (`AllocationSampled` events carry the type name; off by default, zero cost when disabled).
- `SampledAllocationEvent` — type name, sampled size, bounded allocation-site stack (methods only, approximate when inlined).
- `SampledAllocationTracker` — bounded per-type totals; `GetTopTypes(n)` feeds LOH top-type reporting.

### Heuristics

- `ObjectSurvivalHeuristic` (engine/internal)
- `Gen2GrowthSlopeHeuristic.Evaluate(...)`
- `LohFragmentationHeuristic.Evaluate(...)` / `EvaluateFromRuntime(...)`
- `PinnedObjectHeuristic.Evaluate(...)`
- `UnmanagedMemoryGrowthHeuristic.Evaluate(...)` / `EvaluateFromRuntime()`
- `StaticCollectionMonitor` / `StaticCollectionTracker` (bounded O(1) sampling window)
- `ILeakHeuristicEvaluator` / `LeakEvaluationContext` — plug domain-specific detection into the engine: register with `MemSentinelOptions.AddHeuristic(...)`; evaluated in registration order after the built-in survival check declines, isolated like sinks, one alert per target. Contract: deterministic, no target retention, may throw (isolated).

### Reporting

- `AlertIncidentCorrelator` / `AlertIncident` — groups repeated alerts per target into bounded incidents: identity, first/last seen, count, rate per minute (one-minute floor), latest severity/category/description, last known retention path. Least-recently-seen eviction with ordinal tie-break; snapshots ordered by last seen.

### Retention resolver contract

- `IRetentionPathResolver.ResolveRetentionPath(object target)` returns `RetentionPath?`.
- Core has no ClrMD dependency; provide resolver from Diagnostics.ClrMD package.

## Diagnostics.ClrMD (`Jeninnet.MemSentinel.Diagnostics.ClrMD`)

- `ClrMdSnapshot.CreateForCurrentProcess()` / `TryCreateForProcess(...)` (on-demand snapshot; no host crash on failure).
- `ReverseReferenceGraphBuilder`, `RetentionPathFinder` (bounded/cancellable).
- `IRetentionPathClassifier`, `CompositeRetentionPathClassifier` (event handler, closure, async state machine, static collection).
- `ClrMdRetentionResolver : IRetentionPathResolver` — on-demand, rate-limited; pass to `CoreSentinelEngine`.
  Attaches portable-PDB source locations and retained sizes (`retainedBytes=N (exact|approximate)`)
  to path segments; degrades gracefully when PDBs are absent or budgets are exceeded (never throws).
- `DominatorAnalysis.Compute(graph, roots, ...)` — exact Cooper-Harvey-Kennedy immediate dominators
  with bottom-up retained sizes over the bounded reverse graph; truncated or over-budget inputs degrade
  deterministically to shallow object-size sums labeled `IsApproximate`. Unreachable objects excluded.
- `DominatorOptions` (node-count gate + duration backstop) and `DominatorResult` (per-address retained
  bytes + immediate dominators + approximation flag).
- `ClrMdSnapshot.CreateForDumpFile(...)` / `TryCreateForDumpFile(...)` — offline `.dmp` import
  (Windows minidumps and Linux core dumps with DAC/heap memory); corrupt dumps return `false`.
- `DumpRetentionAnalyzer.Analyze(dumpPath, targetTypeName, ...)` — budgeted end-to-end dump
  analysis reusing graph/retention/classifier/attribution; the documented API behind the
  `memsentinel analyze` verb. `DumpAnalysisOptions` carries graph + finder budgets.
- `DumpHeapAnalyzer.AnalyzeTypes(dumpPath, targetTypes, ...)` — whole-dump batch analysis: one dump
  open, per-type retention summaries (instances, shallow/retained bytes, approximation flag, sample
  path, diagnosis) with per-type bounded budgets.
- `Symbols.PdbSourceAttributor` — `TryGetMethodSourceLocation` (exact MethodDef token),
  `TryGetFirstMethodSourceLocation`, `TryGetTypeSourceLocation` (TypeDef via its own metadata
  methods; approximate file-level location). On-demand, cached, best-effort; renders file names only.
- New dependency: `System.Reflection.Metadata` 10.0.15 + `System.Collections.Immutable` 10.0.15
  (both MIT, `dotnet/runtime`; see `docs/adr/004-pdb-source-attribution.md`).

## ASP.NET Core (`Jeninnet.MemSentinel.AspNetCore`)

```csharp
builder.Services.AddMemSentinel(options => {
    options.Enabled = true;
    // options.EnableReportEndpoint = true;
    // options.EnableDashboard = true;
    // options.EnableTelemetry = true;
});
var app = builder.Build();
app.UseMemSentinel();
app.MapMemSentinelReport();      // opt-in
app.MapMemSentinelDashboard();    // opt-in
```

- `AddMemSentinel(...)` — idempotent DI registration (binds `MemSentinel` config section).
- `UseMemSentinel()` — request boundary tracking (IOptionsMonitor runtime toggle).
- `IScopedLeakWatchTarget` — opt-in marker for scoped service capture diagnostics (`CapturingSingletonName`).
- `MapMemSentinelReport()` / `MapMemSentinelDashboard()` — disabled by default; protect with auth. The
  report schema `1.1` includes correlated `incidents[]` (identity, first/last seen, count, rate)
  alongside suspects and recent alerts; incident state is bounded by `ReportMaxIncidents`.
- Telemetry (`EnableTelemetry`): Meter/ActivitySource `Jeninnet.MemSentinel`.

## Blazor (`Jeninnet.MemSentinel.Blazor`)

```csharp
builder.Services.AddMemSentinel();
builder.Services.AddMemSentinelBlazor();
```

- `AddMemSentinelBlazor()` — registers `CircuitMemoryTracker` and `ComponentLifecycleWatcher` (opt-in).
- `ComponentLifecycleWatcher.Track(circuitId, componentName, resourceName, isDisposed)` for disposable subscriptions/timers.

## Hosting (`Jeninnet.MemSentinel.Hosting`)

```csharp
builder.Services.AddMemSentinel();
builder.Services.AddMemSentinelHosting();
```

- `AddMemSentinelHosting()` — registers `WorkerLoopWatchdog` and `MessageScopeTracker`.
- `WorkerLoopWatchdog.ObserveIteration(...)` / capture helpers for async loop state retention.
- `MessageMemoryScope` / `MessageScopeTracker` for per-message allocation traffic.

## Desktop (`Jeninnet.MemSentinel.Desktop`, Windows)

- `WpfWindowLifecycleTracker` — verifies WPF window/DataContext release after close.
- `WinFormsLifecycleTracker` — verifies WinForms form/view-model release after close/dispose.
- `LifecycleRegistration` — `Verify()` gives a view-model release verdict only once the window/form itself is gone (no false positive while the owner is alive), and publishes one alert if it leaked.
- `GdiUserHandleMonitor` — reports GDI/USER handle growth.

## Analyzers (`Jeninnet.MemSentinel.Analyzers`)

- `MEM001` EventSubscriptionAnalyzer (code fix)
- `MEM002` CaptiveDependencyAnalyzer
- `MEM003` AsyncLoopCaptureAnalyzer
- `MEM004` UndisposedLocalAnalyzer (code fix: `using` declaration)
- `MEM005` AsyncVoidAnalyzer (code fix: `async Task` for unambiguous signatures)
- `MEM006` TimerCaptureAnalyzer (code fix: implement `IDisposable`, dispose the field)
- `MEM007` StaticCollectionGrowthAnalyzer (no fix: eviction policy is a design decision)
- `MEM008` HttpClientAnalyzer (no fix: sharing changes lifetime semantics)
- `MEM009` DbContextCaptureAnalyzer (code fix: implement `IDisposable`, dispose the field)

See `docs/rules/`.

## Tool (`memsentinel` CLI, unpacked console exe)

- `check <path>` — runs MEM001–MEM009 over `.cs` sources without building (exit `2` on findings).
- `budget <baseline> <current>` — diffs versioned snapshot files with a `--max-new-bytes` leak budget (exit `2` when exceeded).
- `analyze <dump>` — offline `.dmp` analysis over `DumpHeapAnalyzer`, with `--snapshot-out` recording for `budget`.

See `docs/cli.md`.

## Testing (`Jeninnet.MemSentinel.Testing`)

```csharp
using Jeninnet.MemSentinel.Testing;

var probe = new MemoryLeakProbe();
probe.Track(cacheEntry, "orders-cache"); // weak reference: never keeps it alive
var snapshot = probe.Capture();         // full collections, survivors, traffic
if(snapshot.HasLeaks) { Console.WriteLine(snapshot.Describe()); }
var diff = snapshot.Diff(baseline);      // new vs resolved leaks
```

- `MemoryLeakProbe` / `MemoryProbeOptions` — weak tracking, full-collection capture, capacity and rounds.
- `MemorySnapshot` / `MemorySnapshotDiff` / `LeakedObject` — immutable results and multiset diffing.
- `MemoryTraffic` — cumulative allocated bytes + managed heap with deltas.
- No test-framework reference.

## Testing.MSTest (`Jeninnet.MemSentinel.Testing.MSTest`)

- `probe.ShouldNotHaveLeaked()` / `probe.ShouldHaveLeaked()` — capture and assert, returning the snapshot.
- `snapshot.ShouldNotHaveLeaked()` / `snapshot.ShouldHaveLeaked()`.
- `snapshot.ShouldNotExceedTraffic(maxAllocatedBytes)` — traffic budget.
- `current.ShouldNotHaveGrownSince(baseline)` — no new leaks since a baseline snapshot.

## Maui (`Jeninnet.MemSentinel.Maui`)

```csharp
using Jeninnet.MemSentinel.Maui;

var tracker = new PageLifecycleTracker(sentinel, sink);
var registration = tracker.TrackPage(page); // watches page, captures BindingContext
if(!registration.Verify()) {
    // BindingContext/view model still reachable after the page was released
}
```

- `PageLifecycleTracker` / `PageLifecycleRegistration` — weak page registration, weak BindingContext capture, forced-collection verdict, one alert per leaked registration.
- `MauiPageExtensions.TrackPage(...)` — MAUI glue passing the page and its BindingContext.
- Targets `net11.0` (MAUI 11 platform-neutral controls asset); device/platform-head runs are out of scope (see ADR 008). Unity reach is an `ADR-BOUNDARY` (ADR 009).
