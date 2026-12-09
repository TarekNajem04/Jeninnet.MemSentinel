# Test assertion policy

Tests use **only** our `Jeninnet.Assertions` library (`Should()`).

- `src/` never references a test framework.
- MSTest is the runner only: attributes (`[TestClass]`, `[TestMethod]`), test host, test adapter.
  `Assert.*`, `CollectionAssert`, `StringAssert` — or any other assertion library
  (xUnit, NUnit, FluentAssertions, Shouldly) — are forbidden in `tests/`.
- Analyzer tests additionally use the Roslyn testing harness
  (`Microsoft.CodeAnalysis.CSharp.*.Testing.MSTest`) as snippets runner; they are excluded
  from the textual scan because they embed C# snippets as analyzer inputs.

## Usage

```pwsh
pwsh scripts/test/check-assert-usage.ps1
```

Runs in CI (format job) and fails on any `Assert.` occurrence outside the exclusion.

## Cross-platform test runner

```pwsh
pwsh scripts/test/run-tests.ps1 -Configuration Release
```

Runs every `tests/*.Tests/*.Tests.csproj` with identical arguments. Projects that
are Windows-only (a `-windows` target framework, `UseWPF`, `UseWindowsForms` —
today the Desktop/WPF tests) are **skipped off Windows** because their testhost
cannot execute on Linux/macOS runners; a plain `dotnet test` on the whole
solution would fail there. Skips are printed (`SKIP <project> (Windows-only:
...)`) and any executed failure fails the run.

CI (build-and-test matrix, SonarCloud, package validation) calls this script
instead of `dotnet test` on the solution:

```pwsh
pwsh scripts/test/run-tests.ps1 -Configuration Release -NoBuild `
  -Settings tests/coverage.runsettings -Collect 'XPlat Code Coverage' `
  -Trx -ResultsDirectory TestResults/ubuntu-latest
```

`-ExcludeWindowsOnly` forces the skip even on Windows, reproducing the
Linux/macOS CI legs from a Windows machine. `-BlameHangTimeout 5m` adds the
test-platform hang guard used by the publish workflow.
