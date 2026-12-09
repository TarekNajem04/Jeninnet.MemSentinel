# v1.0.0-preview.1 Readiness Checklist

> Status: **v1.0.0-preview.1 released** (tag, GitHub release, and NuGet publish done on 2026-12-09).

## Quality gates

- [x] Build: `dotnet build Jeninnet.MemSentinel.slnx -c Release` — 0 warnings, 0 errors.
- [x] Tests: `dotnet test Jeninnet.MemSentinel.slnx -c Release --no-build` — passing (0 failed).
- [x] Format: `dotnet format --verify-no-changes` — clean.
- [x] DocFX: `dotnet tool run docfx docs/docfx.json --warningsAsErrors` — 0 warnings.

## Performance

- [x] Benchmarks present (Watch, middleware, listener, ClrMD retention analysis).
- [x] Baseline published: `src/Jeninnet.MemSentinel.Benchmarks/baseline-report.md` and README.
- [ ] Middleware gate <= 500 ns / <= 64 B per request — **NOT MET** (measured 55.0 ns / 0 B (fast path, no scoped targets); Watch alone 88 B).
- [x] Idle background CPU < 1% — event-driven listener, no polling busy loop (design evidence).

## Coverage / validation

- [x] Unit/integration/scenario tests cover core heuristics, ClrMD, integrations, and scenarios 01-10.
- [x] Architecture tests enforce package dependency boundaries.
- [x] Package validation workflow (PR dry-run) packs with `EnablePackageValidation=true` and verifies all 10 packages.
- [x] Publish workflow validates tag/version/release notes, packs, verifies all 10 packages, pushes symbols+packages (OIDC).

## Packages (7)

- [x] Jeninnet.MemSentinel.Core
- [x] Jeninnet.MemSentinel.Diagnostics.ClrMD
- [x] Jeninnet.MemSentinel.AspNetCore
- [x] Jeninnet.MemSentinel.Blazor
- [x] Jeninnet.MemSentinel.Hosting
- [x] Jeninnet.MemSentinel.Desktop
- [x] Jeninnet.MemSentinel.Analyzers

## Governance / docs

- [x] PublicAPI.Shipped.txt / PublicAPI.Unshipped.txt exist for every package.
- [x] CHANGELOG.md updated.
- [x] Release notes draft: `docs/releases/v1.0.0-preview.1.md` and `.github/release-notes/v1.0.0-preview.1.md`.
- [x] SECURITY.md, SUPPORT.md, CODEOWNERS present.
- [x] CodeQL (Default Setup) and SonarCloud workflows present.
- [x] README + package READMEs + docs site/API/scenarios/troubleshooting/publishing.
- [x] Trim smoke sample: `samples/Jeninnet.MemSentinel.Sample.AotSmoke` (trimmed publish clean; ClrMD documented as non-trim-safe).

## Release (manual, not performed)

- [ ] Confirm NuGet Trusted Publishing policy + `NUGET_USER` variable + `production` environment protection.
- [ ] Create/approve release notes.
- [ ] Create tag `v1.0.0-preview.1` and push (owner action).
- [ ] Verify GitHub Actions publish + GitHub Release + NuGet availability.
