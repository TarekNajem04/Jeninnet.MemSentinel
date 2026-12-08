# Blazor Server sample

Minimal Blazor Server sample using `Jeninnet.MemSentinel.AspNetCore` and
`Jeninnet.MemSentinel.Blazor`: a component that subscribes to a singleton event hub and never
unsubscribes versus one that detaches on dispose.

| Item | Value |
|---|---|
| App model | Blazor Server |
| Packages | `Jeninnet.MemSentinel.AspNetCore`, `Jeninnet.MemSentinel.Blazor`, `Jeninnet.MemSentinel.Core` |
| Leak pattern | Component subscribes to a singleton hub without unsubscribing |
| Fixed pattern | Component unsubscribes in `Dispose` |
| Framework | `net10.0` |

## What it shows

- **Leaking pattern**: every visited component stays reachable from the long-lived hub.
- **Fixed pattern**: the hub loses the handler when the component is disposed.

## Run

```powershell
dotnet run --project samples/Jeninnet.MemSentinel.Sample.BlazorServer
```

Open the app, toggle **Fixed mode**, navigate between pages/components repeatedly, then check the
console.

## What to expect

- Leaky mode: the hub's handler count grows with each visit and closed circuits remain reachable.
- Fixed mode: the handler count returns to its baseline on dispose.
- MemSentinel Blazor/ASP.NET Core services are registered for circuit and request monitoring.

## Related

- [Samples overview](../../docs/samples.md)
- [Scenarios — event-handler retention](../../docs/scenarios.md)
