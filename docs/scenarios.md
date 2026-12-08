# Scenarios

`Jeninnet.MemSentinel` targets real .NET memory leak/fault patterns. Scenarios are backed by integration tests (see `tests/` and `docs/requirements.md` traceability).

| Scenario | What goes wrong | MemSentinel signal | Test |
|---|---|---|---|
| 01 Unmanaged/native interop leak | Native memory allocated but never freed | `UnmanagedMemoryGrowth` alert with MB delta | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario01UnmanagedLeakTests.cs` |
| 02 Async state machine capture | Large local captured across awaited loop | ClrMD identifies `d__` state machine and captured field | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario02AsyncStateMachineTests.cs` |
| 03 LOH fragmentation | Many large allocations/frees fragment LOH | `HighLohFragmentation` warning with top allocation types | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario03LohFragmentationTests.cs` |
| 04 Long-lived pinning | Pinned handle survives collections | Pinned-object alert with candidate type | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario04PinnedObjectTests.cs` |
| 05 Closure `this` capture | Lambda captures `this` into singleton | Classifier reports DisplayClass and captured parent type | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario05ClosureCaptureTests.cs` |
| 06 Captive dependency | Scoped service captured by singleton | Request tracking reports surviving scoped instances and captor | `tests/Jeninnet.MemSentinel.AspNetCore.Tests/Scenario06CaptiveDependencyTests.cs` |
| 07 Linked cancellation token leak | Linked CTS not disposed from long-lived token | Abnormal CTS survival growth detected; long-lived source identified | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario07LinkedCancellationTokenLeakTests.cs` |
| 08 Unbounded static cache | Static dictionary grows without eviction | Monotonic growth alert names declaring type/field | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario08StaticCacheGrowthTests.cs` |
| 09 Unsubscribed event handler | Listener subscribes to publisher, never unsubscribes | Event handler classifier names EventHandler/MulticastDelegate root and publisher/event | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario09EventHandlerLeakTests.cs` |
| 10 Hidden `Memory<T>` slice retention | Small slice retains large backing array | ClrMD heap confirms retained large backing array (copy control releases) | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario10MemorySliceRetentionTests.cs` |

See also [requirements traceability](requirements.md) and [samples](samples.md).
