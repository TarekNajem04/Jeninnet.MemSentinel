# Jeninnet.MemSentinel.Core

Core in-process memory-leak and GC watchdog for .NET: contracts, engine, weak-reference tracking, heuristics, and alert sinks.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Core
```

## Quick start

```csharp
using Jeninnet.MemSentinel.Core.Abstractions;
using Jeninnet.MemSentinel.Core.Engine;
using Jeninnet.MemSentinel.Core.Models;
using Jeninnet.MemSentinel.Core.Options;

var sink = new ConsoleSink();
await using var sentinel = new CoreSentinelEngine(sink, new MemSentinelOptions());

sentinel.Watch(myObject, tag: "my-object", maxSurvivedGen2Collections: 2);

sealed class ConsoleSink : IAlertSink {
    public void Publish(MemoryAlert alert) =>
        Console.WriteLine($"[{alert.Severity}] {alert.Category}: {alert.TargetName} - {alert.Description}");
}
```

## Main APIs

- `IMemSentinel` / `CoreSentinelEngine` — watch objects via weak references.
- `MemoryAlert` (`Timestamp`, `Severity`, `Category`, `TargetName`, `Description`, `RetentionPath`).
- `IAlertSink` — alert delivery.
- `MemSentinelOptions` — thresholds/capacity/feature toggles.
- Heuristics: object survival, Gen2 slope, LOH fragmentation, pinned objects, unmanaged growth, static collection growth.
- Pluggable heuristics: implement `ILeakHeuristicEvaluator` and register with `MemSentinelOptions.AddHeuristic(...)`; the engine evaluates them in order on the same Gen2-gated path, isolates failures, and applies the same one-alert-per-target budget.
- Diagnostics: `RuntimeDiagnosticsListener` (GC events; opt-in sampled-allocation tracking with bounded call stacks) and `SampledAllocationTracker` (per-type totals, top allocating types).
- `IRetentionPathResolver` contract (ClrMD implementation in `Jeninnet.MemSentinel.Diagnostics.ClrMD`).
- Sinks: `ConsoleAlertSink`, `JsonAlertSink`, `LoggerAlertSink`, `WebhookAlertSink` (Slack/Teams).

## Webhook alerts (Slack / Teams)

```csharp
var options = new WebhookSinkOptions {
    Timeout = TimeSpan.FromSeconds(10),
    MaxQueueLength = 1000,
    MaxDeliveryAttempts = 3,
    RetryDelay = TimeSpan.FromSeconds(1),
};

await using var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/hook"), options);
```

The sink posts a `{"text": ...}` JSON document accepted by Slack incoming webhooks and Teams
incoming-webhook connectors. Delivery runs on a bounded background queue: `Publish` never blocks,
a full queue drops the oldest alert (counted in `DroppedAlerts`), and failures never throw into
the host. The endpoint URL is never logged or embedded in exceptions.

## Supported frameworks

`netstandard2.0`, `net8.0`, `net10.0`, `net11.0`.

## License

MIT. See repository root for details.
