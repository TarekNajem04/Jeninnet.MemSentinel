# Jeninnet.MemSentinel.Testing.MSTest

MSTest assertion entry points for the `Jeninnet.MemSentinel.Testing` memory-leak probe.

> **Status:** `1.0.0-preview.1` published on NuGet (prerelease); active development. **Pre-1.0:** the API may change without notice; compatibility is guaranteed only from `1.0.0` onward.

## Install (when published)

```powershell
dotnet add package Jeninnet.MemSentinel.Testing.MSTest
```

## Usage

```csharp
using Jeninnet.MemSentinel.Testing;
using Jeninnet.MemSentinel.Testing.MSTest;

[TestMethod]
public void ServiceIsReleasedAfterDispose() {
    var probe = new MemoryLeakProbe();
    var service = CreateService();
    probe.Track(service, "orders-service");
    service.Dispose();
    service = null;
    probe.ShouldNotHaveLeaked();          // captures and asserts
}

[TestMethod]
public void BrokenCacheIsDetected() {
    var probe = new MemoryLeakProbe();
    probe.Track(LeakyCache.Instance, "cache");
    probe.ShouldHaveLeaked();
}

[TestMethod]
public void NoTrafficRegression() {
    var probe = new MemoryLeakProbe();
    var baseline = probe.Capture();
    RunWorkload();
    var current = probe.Capture();
    current.ShouldNotExceedTraffic(maxAllocatedBytes: 1_000_000);
    current.ShouldNotHaveGrownSince(baseline);
}
```

Failures throw `AssertFailedException`, so Test Explorer reports them as assertion failures with
the deterministic snapshot report in the message.

## Supported frameworks

`net8.0`, `net10.0`, `net11.0` (MSTest.TestFramework dependency).

## License

MIT.
