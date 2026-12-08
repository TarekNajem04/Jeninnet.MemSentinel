# AOT smoke sample

Trim smoke test for the `Jeninnet.MemSentinel.Core` surface only
(`CoreSentinelEngine.Watch`, options, heuristics).

| Item | Value |
|---|---|
| App model | Console, trimmed publish |
| Package | `Jeninnet.MemSentinel.Core` |
| Purpose | Prove the core stays trim-safe (`PublishTrimmed`) |
| Framework | `net10.0` |

## Why this exists

- `Core` uses only `GetType()`, `WeakReference`, channels, and EventListener: safe for
  `PublishTrimmed`.
- `Diagnostics.ClrMD` loads DAC/runtime internals on demand and is **not** trim/NativeAOT-safe; it
  is intentionally not referenced here.

## Verify

```powershell
dotnet publish samples/Jeninnet.MemSentinel.Sample.AotSmoke/Jeninnet.MemSentinel.Sample.AotSmoke.csproj -c Release -r win-x64
```

Must complete with 0 warnings/errors. Full `PublishAot` (NativeAOT toolchain) is not enabled in CI;
trimmed publish is the supported smoke gate.

## Related

- [Samples overview](../../docs/samples.md)
- [Troubleshooting](../../docs/troubleshooting.md)
