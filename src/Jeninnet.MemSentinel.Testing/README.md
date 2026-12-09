# Jeninnet.MemSentinel.Testing

Framework-agnostic memory-leak probe and snapshot diffing for tests of `Jeninnet.MemSentinel` consumers.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Testing
```

## Usage

```csharp
using Jeninnet.MemSentinel.Testing;

var probe = new MemoryLeakProbe();
probe.Track(cacheEntry, "orders-cache");       // weak: the probe never keeps it alive

var snapshot = probe.Capture();                // forces full collections, records survivors
if(snapshot.HasLeaks) {
    Console.WriteLine(snapshot.Describe());   // deterministic report
}

var diff = snapshot.Diff(baseline);            // new vs resolved leaks + allocation delta
```

- `MemoryLeakProbe` — weak-reference tracking, full-collection capture, per-type survivors with Gen2 survival counts.
- `MemorySnapshot` / `MemorySnapshotDiff` / `LeakedObject` — immutable results, multiset diffing, deterministic rendering.
- `MemoryTraffic` — allocated-bytes and managed-heap counters with deltas (traffic budgets).
- `MemoryProbeOptions` — capacity and collection rounds, validated at construction.

No test-framework reference: use it from any runner, or add `Jeninnet.MemSentinel.Testing.MSTest`
for ready-made `Should*` assertions.

## Supported frameworks

`net8.0`, `net10.0`, `net11.0`.

## License

MIT.
