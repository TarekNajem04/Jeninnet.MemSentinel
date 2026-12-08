# Security Policy

## Supported versions

`Jeninnet.MemSentinel` is pre-release. No version is currently published or supported for production
use. Once packages are published, this section will list the supported lines.

| Version | Supported |
|---|---|
| (none published) | — |

## Reporting a vulnerability

Please **do not** open a public issue for a security vulnerability.

Report it through the repository's
[private security advisory](https://github.com/TarekNajem04/Jeninnet.MemSentinel/security/advisories/new)
form. Include:

- the affected package and version;
- a description of the issue and its impact;
- the minimal reproduction steps;
- any suggested mitigation.

Maintainers will acknowledge the report, investigate, and coordinate a fix and disclosure timeline.

## Scope notes

`Jeninnet.MemSentinel` is a privileged in-process observer. Security-sensitive areas include:

- heap-content and personal-data handling in deep analysis;
- opt-in network exporters and their default state;
- the report endpoint and dashboard exposure;
- dependency and supply-chain integrity.

Reports that demonstrate unintended data exposure, hidden network egress, or a way to crash the host
through the diagnostics pipeline are especially welcome.
