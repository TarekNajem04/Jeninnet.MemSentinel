# Web API sample

Minimal ASP.NET Core API sample using `Jeninnet.MemSentinel.AspNetCore`: a captive dependency
(singleton captures scoped instances) versus correct request-scoped usage.

| Item | Value |
|---|---|
| App model | ASP.NET Core (minimal API) |
| Packages | `Jeninnet.MemSentinel.AspNetCore`, `Jeninnet.MemSentinel.Core` |
| Leak pattern | Singleton captures `ScopedService` instances across requests |
| Fixed pattern | Scoped service used only inside its request scope |
| Framework | `net10.0` |

## What it shows

- **Leaking pattern (`/leak`)**: the singleton keeps every scoped instance it sees, so they
  survive long past their request boundary.
- **Fixed pattern (`/fixed`)**: the scoped service is resolved and used within the request only.

## Run

```powershell
dotnet run --project samples/Jeninnet.MemSentinel.Sample.WebApi
```

Then call:

- `GET http://localhost:5000/leak` several times (leaking)
- `GET http://localhost:5000/fixed` several times (fixed/control)

## What to expect

- `/leak`: the captured count grows and MemSentinel logs `[ALERT]` lines for scoped instances that
  survived the request boundary, naming the likely captor singleton.
- `/fixed`: no surviving scoped state.
- `/memsentinel/report` (when enabled) returns the JSON report with suspects and incidents.

## Related

- [Samples overview](../../docs/samples.md)
- [Scenarios — captive dependency](../../docs/scenarios.md)
