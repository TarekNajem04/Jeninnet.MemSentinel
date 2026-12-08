# Pull request

## Summary

<!-- What problem does this change solve, and how? -->

## Type of change

- [ ] Bug fix (non-breaking)
- [ ] New feature (non-breaking)
- [ ] Breaking change
- [ ] Documentation only
- [ ] Build / CI / tooling

## Checklist

- [ ] `dotnet build Jeninnet.MemSentinel.slnx -c Release` is clean (zero warnings)
- [ ] `dotnet test Jeninnet.MemSentinel.slnx -c Release --no-build` passes
- [ ] `dotnet format Jeninnet.MemSentinel.slnx --verify-no-changes` passes
- [ ] Tests cover the behavioral change
- [ ] XML documentation covers new public members
- [ ] `CHANGELOG.md` is updated under `[Unreleased]`
- [ ] An ADR is added if the change alters architecture, a public contract, package identity, supported
      frameworks, licensing, or the security model
- [ ] No secrets, private data, or machine-specific paths are included

## Verification

<!-- Commands run and their results. -->
