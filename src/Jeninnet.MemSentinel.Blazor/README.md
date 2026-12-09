# Jeninnet.MemSentinel.Blazor

Blazor circuit and component lifecycle tracking for `Jeninnet.MemSentinel`.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Blazor
```

## Usage

```csharp
builder.Services.AddMemSentinel();
builder.Services.AddMemSentinelBlazor();
```

- Opt-in: does not change default Blazor behavior unless registered.
- `CircuitMemoryTracker` (CircuitHandler) observes circuit open/close.
- `ComponentLifecycleWatcher` tracks subscriptions/timers and reports undisposed items on circuit close.

```csharp
watcher.Track(circuit.Id, nameof(MyComponent), "timer", () => _timerDisposed);
```

## Supported frameworks

`net8.0`, `net10.0`, `net11.0`.

## License

MIT.
