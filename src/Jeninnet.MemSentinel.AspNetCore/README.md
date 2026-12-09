# Jeninnet.MemSentinel.AspNetCore

ASP.NET Core integration for `Jeninnet.MemSentinel`.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.AspNetCore
```

## Usage

```csharp
using Jeninnet.MemSentinel.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMemSentinel(options => {
    options.Enabled = true;
});

var app = builder.Build();
app.UseMemSentinel();
app.Run();
```

## Features

- `AddMemSentinel(...)` — idempotent DI registration; binds `MemSentinel` config section and validates options.
- `UseMemSentinel()` — request boundary tracking; runtime enable/disable via `IOptionsMonitor`.
- Tracks `HttpContext` and scoped services implementing `IScopedLeakWatchTarget` (weak refs).
- Reports scoped services surviving 10+ requests and names captor singleton when known.

## Diagnostics report endpoint (opt-in)

```csharp
builder.Services.AddMemSentinel(options => {
    options.EnableReportEndpoint = true;
    options.ReportPath = "/memsentinel/report"; // default
});

app.UseRouting();
app.MapMemSentinelReport(); // protect with auth/network restrictions
```

JSON schema `1.1`: `timestamp`, `memory` (gcTotalMemoryBytes/gen0/gen1/gen2), `activeSuspects[]`, `recentAlerts[]`, `incidents[]`.

Migration note (`1.0` → `1.1`): additive only. `incidents[]` was added; every `1.0` field keeps its name and meaning, so consumers that ignore unknown properties need no change. Each incident carries `identity` (target name), `firstSeen`, `lastSeen`, `alertCount`, `ratePerMinute` (one-minute floor), latest `severity`/`category`/`latestDescription`, and `retentionPath` when known. Incident state is bounded by `ReportMaxIncidents` (default 100): the least recently seen incident is evicted when the cap is reached.

## Embedded dashboard (opt-in)

```csharp
builder.Services.AddMemSentinel(options => {
    options.EnableDashboard = true;
    options.DashboardPath = "/memsentinel"; // default
});
app.MapMemSentinelDashboard(); // e.g. .RequireAuthorization()
```

Serves embedded HTML/JS only (no external CDN/network calls). Polls local dashboard data endpoint.

## OpenTelemetry (opt-in)

```csharp
builder.Services.AddMemSentinel(options => options.EnableTelemetry = true);
```

- Meter: `Jeninnet.MemSentinel`
- ActivitySource: `Jeninnet.MemSentinel`
- Metrics: `memsentinel.alerts.count`, `memsentinel.object.survivals`, `memsentinel.memory.heap.size`, `memsentinel.gc.collections.count`
- Activity: `memsentinel.alert` (severity/category/target/description tags)

## Security

Keep report/dashboard disabled by default in production unless needed. Protect with authentication/authorization and network restrictions.

## Supported frameworks

`net8.0`, `net10.0`, `net11.0`.

## License

MIT.
