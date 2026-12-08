# Requirements Traceability

This document maps implemented scenarios/tests to functional requirements.

| Requirement | Scenario / Task | Evidence |
|---|---|---|
| FR-02 (unmanaged/native memory growth detection) | Scenario 01 | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario01UnmanagedLeakTests.cs` allocates ~200MB via `Marshal.AllocHGlobal`, evaluates `UnmanagedMemoryGrowthHeuristic`, asserts `UnmanagedMemoryGrowth` alert with MB delta. |
| FR-04 (actionable memory alert details) | Scenario 01 | Alert description includes MB delta/private/managed/threshold values (`UnmanagedMemoryGrowthHeuristic`). |
| FR-05 (retention path / root-cause evidence) | Scenario 02 | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario02AsyncStateMachineTests.cs` captures a 50MB buffer across an endless awaited loop and reports compiler-generated `d__` state machine type, function name, and captured field. |
| FR-05 (retention path / root-cause evidence) | Scenario 05 | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario05ClosureCaptureTests.cs` stores this-capturing lambda in singleton, classifier reports DisplayClass and captured parent type; static no-capture case does not report. |
| FR-04 (actionable memory alert details) | Scenario 07 | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario07LinkedCancellationTokenLeakTests.cs` reports long-lived token source and surviving linked CTS count. |
| FR-05 (retention path / root-cause evidence) | Scenario 07 | Alert identifies long-lived token source holding linked registrations; engine detects abnormal linked CTS survival growth. |
| FR-04 (actionable memory alert details) | Scenario 08 | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario08StaticCacheGrowthTests.cs` reports monotonic static collection growth with declaring type and field name. |
| FR-05 (retention path / root-cause evidence) | Scenario 08 | Alert names declaring type and field for unbounded static cache; bounded eviction control produces no alert. |
| FR-03 (event subscription leak detection) | Scenario 09 | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario09EventHandlerLeakTests.cs` unsubscribed handler retained by publisher; classifier reports EventHandler/MulticastDelegate root and names event/publisher type. |
| FR-05 (retention path / root-cause evidence) | Scenario 09 | Retention path names event and publisher type; unsubscribed control case does not classify. |
| FR-05 (retention path / root-cause evidence) | Scenario 10 | `tests/Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests/Scenario10MemorySliceRetentionTests.cs` proves small `ReadOnlyMemory<char>` slice retains 5MB backing char array (ClrMD heap confirms) while copied string control does not. |
| FR-02 (LOH fragmentation detection) | Scenario 03 | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario03LohFragmentationTests.cs` exercises LOH allocations/releases and asserts `HighLohFragmentation` warning above 40% with top 3 types. |
| FR-04 (actionable memory alert details) | Scenario 03 | Alert names top LOH allocation types and fragmentation percentage. |
| FR-02 (pinned object detection) | Scenario 04 | `tests/Jeninnet.MemSentinel.Integration.Tests/Scenario04PinnedObjectTests.cs` pins object across 2 collections and asserts pinned-object alert with candidate type; short-lived pin does not alert. |
| FR-01 (object survival / leak detection) | Scenario 06 | `tests/Jeninnet.MemSentinel.AspNetCore.Tests/Scenario06CaptiveDependencyTests.cs` captive scoped dependency in singleton reports surviving scoped instances after requests; control case clean. |
| FR-03 (ASP.NET Core integration / request-scoped tracking) | Scenario 06 | Request boundary tracking reports captive dependency with scoped service and capturing singleton names. |
