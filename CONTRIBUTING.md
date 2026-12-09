# Contributing

Thank you for contributing to `Jeninnet.MemSentinel`. This guide describes the local workflow and the
quality gates. `.editorconfig` is the binding code-style contract.

## Current project status

`Jeninnet.MemSentinel` is in an API stabilization phase. During this stage the internal architecture,
CI/CD pipelines, quality gates, release process, and public APIs are still being refined and validated.

To maintain consistency and avoid unnecessary breaking changes, source-code contributions are
temporarily limited to project maintainers; external code contributions will be opened publicly once
the project reaches a stable baseline. The most valuable contributions right now are bug reports,
feature requests, design discussions, API feedback, documentation improvements, and performance,
security, or real-world usage observations (via GitHub Issues or Discussions). Pull requests with
source changes may not be accepted, and documentation pull requests are considered case by case.

## Prerequisites

- .NET SDK as pinned in `global.json` (the .NET 11 SDK line, targeting `net8.0`, `net10.0`, and
  `net11.0`).
- The .NET 8, 10, and 11 runtimes, including the ASP.NET Core and Windows Desktop components for the
  integration and desktop projects.

## Build, test, format

```powershell
dotnet restore
dotnet build Jeninnet.MemSentinel.slnx -c Release
dotnet test Jeninnet.MemSentinel.slnx -c Release --no-build
dotnet format Jeninnet.MemSentinel.slnx --verify-no-changes
```

The build treats warnings as errors and enforces code style. CI fails on any warning, any failing
test, or any formatting difference.

## Code standards

- Read [docs/architecture.md](docs/architecture.md) before changing structure or public contracts.
- Follow the four architecture layers and the one-way package dependencies.
- Prefer the BCL and the approved `Microsoft.Extensions.*` and `Microsoft.AspNetCore.*` surfaces. A new
  dependency needs a recorded justification and a permissive license.
- Use Central Package Management: versions live in `Directory.Packages.props`, never in a `.csproj`.
- Document every public member with XML documentation. The build enforces it.
- Treat GC timing as observable state transitions, not fixed sleeps.
- Do not serialize heap contents, field values, request bodies, or personal data.
- Keep every queue and buffer bounded; overflow must be observable.
- Never let a diagnostics callback throw into the host.

## Warning suppression policy

Diagnostics exist to improve the codebase. Never suppress one to make a build green; resolve it by
improving the code. Suppression is a last resort and needs a justification comment at the
suppression site. The only accepted categories are:

- **Deterministic GC in tests and samples** (`S1215`): leak tests prove survival across
  collections, so they force full GCs. There is no event-driven alternative.
- **Host isolation boundaries** (`CA1031`, `RCS1075`): sink, resolver, and listener callbacks
  catch all exceptions so diagnostics can never crash the monitored application. The catch
  blocks are intentionally empty or logging-only.
- **Benchmark harness constraints** (`CA1822`, `CA1001`): BenchmarkDotNet requires instance
  benchmark methods and owns disposal via `GlobalCleanup`.
- **Compiler-required polyfills** (`S2094`, `IDE0130`): empty `IsExternalInit`/`NullableAttributes`
  shims for `netstandard2.0`; the compiler requires the type to exist.
- **Test-harness lambdas** (`RCS1118`): a test local must stay a variable (not `const`) so the
  lambda captures it and the closure is observable.
- **Multi-target guard helpers** (`CA1510/CA1512/CA2249/CA2250` in `Core.csproj`): modern throw
  helpers do not exist on `netstandard2.0`, so the engine uses explicit guards there.
- **Central `NoWarn`** in `Directory.Build.props` (`1701/1702/1016/2012`, tests `1591`): assembly
  binding assumptions, centrally-set versioning, deliberate `ValueTask` usage, and missing XML
  comments in test-only projects (shared test infrastructure is still documented).

Every `#pragma` carries its reason inline. Do not add a new suppression without one, and do not
broaden an existing `NoWarn` without an architecture decision record.

## Changing an architecture decision

A change to the dependency graph, a public contract, package identity, supported frameworks, licensing,
the security model, or the comparison methodology needs an architecture decision record in
`docs/adr/`. Add a new ADR; do not rewrite an accepted one.

## Commits and pull requests

- Keep commits focused and the message imperative ("Add bounded alert channel").
- Update `CHANGELOG.md` under `[Unreleased]` for every user-visible change.
- Add or update tests for every behavioral change.
- Ensure `dotnet format --verify-no-changes` is clean before opening a pull request.
- Describe the problem, the approach, and the verification you ran.

## Reporting security issues

Do not open a public issue for a vulnerability. Follow [.github/SECURITY.md](.github/SECURITY.md).

## License

By contributing you agree that your contribution is licensed under the MIT License.
