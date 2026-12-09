# Jeninnet.MemSentinel.Analyzers

Roslyn analyzers and code fixes for `Jeninnet.MemSentinel`.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Analyzers
```

## Rules

| ID | Analyzer | Severity | Description | Code fix |
|---|---|---:|---|---|
| MEM001 | `EventSubscriptionAnalyzer` | Warning | Event `+=` subscription has no matching `-=` in `Dispose`/`DisposeAsync` (or type is not disposable). | Yes (`DisposeEventSubscriptionCodeFixProvider`) |
| MEM002 | `CaptiveDependencyAnalyzer` | Warning | Singleton registration captures a scoped dependency (best-effort same-method DI registration analysis). | No |
| MEM003 | `AsyncLoopCaptureAnalyzer` | Warning | Local declared before an awaited unbounded loop is referenced inside the loop (best-effort). | No |
| MEM004 | `UndisposedLocalAnalyzer` | Warning | Local created with `new` is never disposed, returned, or stored (best-effort; factories excluded). | Yes (`UsingDeclarationCodeFixProvider`) |
| MEM005 | `AsyncVoidAnalyzer` | Warning | `async void` method or local function hides lifetime and exceptions (conventional event handlers exempt). | Yes (`AsyncTaskCodeFixProvider`, unambiguous signatures only) |
| MEM006 | `TimerCaptureAnalyzer` | Warning | `System.Threading.Timer` stored in a field captures the owning instance of a non-disposable type. | Yes (`DisposeFieldCodeFixProvider`, shared with MEM009) |
| MEM007 | `StaticCollectionGrowthAnalyzer` | Warning | Static collection field is appended without eviction or reset (best-effort whole-type analysis). | No |
| MEM008 | `HttpClientAnalyzer` | Warning | `HttpClient`/`HttpClientHandler`/`SocketsHttpHandler` created inside a method instead of shared. | No |
| MEM009 | `DbContextCaptureAnalyzer` | Warning | `DbContext` field is assigned but never disposed by its containing type. | Yes (`DisposeFieldCodeFixProvider`, shared with MEM006) |

## Configuration

```ini
dotnet_diagnostic.MEM001.severity = none
dotnet_diagnostic.MEM002.severity = none
dotnet_diagnostic.MEM003.severity = none
dotnet_diagnostic.MEM004.severity = none
dotnet_diagnostic.MEM005.severity = none
dotnet_diagnostic.MEM006.severity = none
dotnet_diagnostic.MEM007.severity = none
dotnet_diagnostic.MEM008.severity = none
dotnet_diagnostic.MEM009.severity = none
```

## Packaging

- Targets `netstandard2.0`, packed as analyzer (`analyzers/dotnet/cs`).
- Package contains analyzer and code-fix assemblies.
- No dependency on Core/ClrMD.

## Documentation

- [MEM001](../../docs/rules/MEM001.md)
- [MEM002](../../docs/rules/MEM002.md)
- [MEM003](../../docs/rules/MEM003.md)
- [MEM004](../../docs/rules/MEM004.md)
- [MEM005](../../docs/rules/MEM005.md)
- [MEM006](../../docs/rules/MEM006.md)
- [MEM007](../../docs/rules/MEM007.md)
- [MEM008](../../docs/rules/MEM008.md)
- [MEM009](../../docs/rules/MEM009.md)

## License

MIT.
