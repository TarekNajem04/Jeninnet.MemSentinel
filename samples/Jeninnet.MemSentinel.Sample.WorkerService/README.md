# Worker Service sample

Minimal worker/hosting sample using `Jeninnet.MemSentinel.Hosting`: a background loop that
retains per-iteration buffers versus one that lets each iteration's buffers go.

| Item | Value |
|---|---|
| App model | Generic Host / Worker Service |
| Package | `Jeninnet.MemSentinel.Hosting` (+ `Jeninnet.MemSentinel.Core`) |
| Leak pattern | Worker keeps every iteration buffer in a list |
| Fixed pattern | Worker allocates, uses, and drops each iteration buffer |
| Framework | `net10.0` |

## What it shows

- **Leaking pattern (`--Mode=leak`)**: the retained list grows without bound.
- **Fixed pattern (`--Mode=fixed`)**: no cross-iteration retention.

## Run

```powershell
dotnet run --project samples/Jeninnet.MemSentinel.Sample.WorkerService -- --Mode=leak
dotnet run --project samples/Jeninnet.MemSentinel.Sample.WorkerService -- --Mode=fixed
```

## What to expect

- Leak mode prints the retained buffer count growing each iteration.
- Fixed mode completes its iterations without retaining buffers.
- `AddMemSentinelHosting()` registers the worker-loop watchdog and message-scope tracker.

## Related

- [Samples overview](../../docs/samples.md)
- [Scenarios](../../docs/scenarios.md)
