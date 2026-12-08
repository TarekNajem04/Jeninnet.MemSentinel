# Publishing (NuGet)

This repository publishes the 10 approved packages via GitHub Actions (`.github/workflows/nuget-publish.yml`) using **NuGet.org Trusted Publishing (OIDC)**.

> **Pre-1.0:** the product is still in development. Publishing a preview or release candidate does not freeze the API; compatibility is guaranteed only from `1.0.0` onward.

## Packages

- `Jeninnet.MemSentinel.Core`
- `Jeninnet.MemSentinel.Diagnostics.ClrMD`
- `Jeninnet.MemSentinel.AspNetCore`
- `Jeninnet.MemSentinel.Blazor`
- `Jeninnet.MemSentinel.Hosting`
- `Jeninnet.MemSentinel.Desktop`
- `Jeninnet.MemSentinel.Analyzers`
- `Jeninnet.MemSentinel.Testing`
- `Jeninnet.MemSentinel.Testing.MSTest`
- `Jeninnet.MemSentinel.Maui`

## Trigger

- Push a `v*` tag (e.g. `v1.0.0-preview.1`) to trigger restore/build/test/pack/validate/publish.
- PRs run `.github/workflows/nuget-validate.yml` (dry-run pack + package validation, no publish).

## Required GitHub / NuGet setup (one-time, owner)

1. **NuGet.org Trusted Publishing policy**: add policy for repository `TarekNajem04/Jeninnet.MemSentinel`, workflow `nuget-publish.yml`, environment `production`.
2. **GitHub repository variable**: `NUGET_USER` = nuget.org profile name (used by `NuGet/login`).
3. **GitHub environment `production`**: require owner reviewers, prevent self-review, restrict deployments to protected `main`/`v*` tags as appropriate.
4. **No static `NUGET_API_KEY` secret**. The workflow exchanges GitHub OIDC token for a short-lived NuGet API key.

## Safety checks

- Pre-1.0 notice is present in `README.md`, the package READMEs, `ROADMAP.md`, and `CHANGELOG.md` (no compatibility guarantee before `1.0.0`).
- Tag version must match package version (validated in workflow).
- Release notes must exist: `docs/releases/v<version>.md`.
- CI must have succeeded for the tagged commit.
- Pack uses `EnablePackageValidation=true`.
- `scripts/release/verify-package.ps1` validates assets/metadata/symbols for each package.
- Symbols (`.snupkg`) are published alongside packages by the same `nuget push` (no separate snupkg push).

## Manual dry run (local)

```powershell
dotnet pack Jeninnet.MemSentinel.slnx -c Release -o artifacts/packages /p:EnablePackageValidation=true
pwsh scripts/release/verify-package.ps1 -PackageDirectory artifacts/packages -PackageId Jeninnet.MemSentinel.Core
```

Repeat verification for each package ID.
