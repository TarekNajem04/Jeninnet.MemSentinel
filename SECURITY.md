# Security Policy

## Supported versions

| Version | Supported |
|---|---|
| 1.0.x (when released) | Yes |
| Pre-release / unreleased source | Best effort |

## Reporting a vulnerability

Please do **not** open a public issue for a suspected security vulnerability.

Report privately to the maintainers via GitHub Security Advisories (preferred, once the repository is hosted on GitHub) or by contacting the repository owner directly.

Include:

- affected package(s) and version/commit
- reproduction steps or proof of concept
- impact assessment
- any suggested mitigation

We will acknowledge receipt, investigate, and coordinate a fix/release before public disclosure when appropriate.

## Security notes

- MemSentinel is local-first by default; telemetry/exporters/endpoints are opt-in.
- Diagnostics report/dashboard endpoints can expose memory posture and type names; protect them with authentication/authorization and network restrictions.
- ClrMD snapshot analysis is on-demand and may require process/runtime permissions.
