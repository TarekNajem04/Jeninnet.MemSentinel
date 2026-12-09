# Jeninnet.MemSentinel.Hosting

Background worker and message-scope watchdog for `Jeninnet.MemSentinel`.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Hosting
```

## Usage

```csharp
builder.Services.AddMemSentinel();
builder.Services.AddMemSentinelHosting();
```

- `WorkerLoopWatchdog` observes loop iterations and detects retained captured state (async-loop capture pattern).
- `MessageScopeTracker` / `MessageMemoryScope` measure per-message memory delta.
- Works with generic host (console/Worker Service/Windows Service).

## Supported frameworks

`net8.0`, `net10.0`, `net11.0`.

## License

MIT.
