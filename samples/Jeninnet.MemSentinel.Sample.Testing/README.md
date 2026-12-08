# Testing sample

Runnable console sample for the framework-agnostic `Jeninnet.MemSentinel.Testing` probe
(no test framework involved).

| Item | Value |
|---|---|
| App model | Console |
| Package | `Jeninnet.MemSentinel.Testing` |
| Purpose | Show a real leak verdict without a device or test runner |
| Framework | `net10.0` |

## What it shows

- One object is retained by a live local (a real leak) and one is created in a separate
  non-inlined method and then dropped (garbage).
- `MemoryLeakProbe.Capture()` forces full collections and reports only the survivor.

## Run

```powershell
dotnet run --project samples/Jeninnet.MemSentinel.Sample.Testing
```

## What to expect

`Describe()` prints `2 tracked, 1 leaked` plus the surviving type and its tag; the transient
entry never appears. The MSTest variant of this sample is in
`tests/Jeninnet.MemSentinel.Testing.Tests`.

## Related

- [Samples overview](../../docs/samples.md)
- [API summary](../../docs/api.md)
