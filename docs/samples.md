# Samples

Runnable samples live under `samples/` and are wired into `Jeninnet.MemSentinel.slnx` (CI builds them). Samples are not packable and are never shipped as package dependencies.

| Sample | What it demonstrates |
|---|---|
| `samples/Jeninnet.MemSentinel.Sample.Console` | Core watch/leak pattern vs fixed (no retained root). |
| `samples/Jeninnet.MemSentinel.Sample.WebApi` | ASP.NET Core captive scoped dependency (leak) vs request-scoped usage (fixed). |
| `samples/Jeninnet.MemSentinel.Sample.BlazorServer` | Blazor component event subscription leak vs `Dispose` unsubscribe fix. |
| `samples/Jeninnet.MemSentinel.Sample.WorkerService` | Worker/background loop retained buffer leak vs fixed processing. |
| `samples/Jeninnet.MemSentinel.Sample.Wpf` | WPF window event-handler leak vs unsubscribe-on-close fix. |
| `samples/Jeninnet.MemSentinel.Sample.Testing` | Framework-agnostic leak probe: retained vs collectible objects. |

Each sample folder contains a `README.md` with run commands and what to observe.
