### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|------
MEM001 | Jeninnet.MemSentinel | Warning | Event subscription may leak
MEM002 | Jeninnet.MemSentinel | Warning | Singleton captures scoped dependency
MEM003 | Jeninnet.MemSentinel | Warning | Async loop may capture long-lived local
MEM004 | Jeninnet.MemSentinel | Warning | Undisposed disposable local
MEM005 | Jeninnet.MemSentinel | Warning | Async void hides lifetime and exceptions
MEM006 | Jeninnet.MemSentinel | Warning | Timer captures owning instance
MEM007 | Jeninnet.MemSentinel | Warning | Static collection grows without eviction
MEM008 | Jeninnet.MemSentinel | Warning | HttpClient created per operation
MEM009 | Jeninnet.MemSentinel | Warning | DbContext held beyond its designed lifetime