# Console sample

Runnable console sample for the core `Jeninnet.MemSentinel` watchdog: a retained buffer cache
(leak) versus buffers with no application root (fixed).

| Item | Value |
|---|---|
| App model | Console |
| Package | `Jeninnet.MemSentinel.Core` |
| Leak pattern | Unbounded buffer cache retained for the process lifetime |
| Fixed pattern | Buffers watched but not rooted, so the GC collects them |
| Framework | `net10.0` |

## What it shows

- **Leaking pattern (`--mode leak`)**: allocates 200 × 64 KiB buffers, keeps them in a cache while
  watching them, then forces Gen2 collections.
- **Fixed pattern (`--mode fixed`)**: allocates buffers in a separate frame, watches them, and does
  not retain them; the last buffer is not kept alive by the loop frame.

## Run

```powershell
dotnet run --project samples/Jeninnet.MemSentinel.Sample.Console -- --mode leak
dotnet run --project samples/Jeninnet.MemSentinel.Sample.Console -- --mode fixed
```

## What to expect

- `leak`: about 200 `[ALERT] Critical ObjectSurvival` lines, one per retained buffer, with the
  survived Gen2 count and threshold.
- `fixed`: no alerts; the buffers become collectible before the engine evaluates them.

The engine polls once per second and evaluates only after a Gen2 collection, so the sample waits
2.5 seconds before shutting down.

## Related

- [Samples overview](../../docs/samples.md)
- [Scenarios](../../docs/scenarios.md)
