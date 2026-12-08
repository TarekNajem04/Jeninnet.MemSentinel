# Shared source

This folder follows the sibling `Jeninnet.Validation/src/shared` shared-source pattern:

- each shared unit lives in its own folder with a `.projitems` file;
- consuming projects import the `.projitems` and get the files in their own project (no shared
  runtime assembly and no package dependency);
- this directory is repository infrastructure, not a NuGet package.

Current units:

| Unit | Consumers | Purpose |
|---|---|---|
| `SampleFixtures` | `Jeninnet.MemSentinel.Tool.Tests` | CLI fixtures for the `memsentinel` verbs: a leaking MEM008 source, a clean source, and a baseline/current snapshot pair. |

## SampleFixtures

- `CheckTarget/LeakyFetcher.cs` — creates an `HttpClient` per call (MEM008).
- `CheckTarget/FixedFetcher.cs` — shares one static `HttpClient` (clean).
- `Snapshots/baseline.json`, `Snapshots/current.json` — a comparable pair that grows by 2560 bytes;
  `budget` passes at a 4096-byte ceiling and fails at 1024.

Run from the repository root:

```powershell
dotnet run --project src/Jeninnet.MemSentinel.Tool -- check src/shared/SampleFixtures/CheckTarget
dotnet run --project src/Jeninnet.MemSentinel.Tool -- budget src/shared/SampleFixtures/Snapshots/baseline.json src/shared/SampleFixtures/Snapshots/current.json --max-new-bytes 4096
```
