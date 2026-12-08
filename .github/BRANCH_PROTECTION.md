# Branch protection

This document records the intended branch protection for the default branch.

## Default branch (`main`)

- Direct pushes are disabled; all changes arrive through a pull request.
- At least one approving review is required, with stale approvals dismissed on new commits.
- Required status checks must pass and the branch must be up to date before merging:
  - build on Windows, Linux, and macOS;
  - tests;
  - `dotnet format --verify-no-changes`;
  - packaging;
  - documentation build.
- Conversation resolution is required before merging.
- Force pushes and branch deletion are disabled.
- Signed commits are recommended.

## Releases

- A release is tagged from a merged `main` (or the designated release target), never from an unmerged
  local branch.
- CI verifies that the package version equals the release tag before publishing.
- Publishing is the terminal step of a release cycle, after the dependency-refresh tasks pass.
