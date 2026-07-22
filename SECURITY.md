# Security Policy

## Sample software notice

NDI GPIO Panel is **reference sample software** provided under the MIT license. It is **not officially supported** as a production product. Use at your own risk.

## Supported versions

Security fixes are applied on the `main` branch. There is no separate long-term support channel for older releases.

## Reporting a vulnerability

If you believe you have found a security issue, please **do not** open a public GitHub issue with exploit details.

Instead, report it through one of:

- [GitHub Security Advisories](https://github.com/NDIConnected/ndi-utils-gpio/security/advisories/new) for this repository (preferred)
- Contact the maintainers via the channels listed in [CONTRIBUTING.md](CONTRIBUTING.md)

Include steps to reproduce, affected version, and impact if known.

## Known security posture

This sample exchanges GPIO commands over **NDI metadata** on the local network. There is **no authentication** on sender or receiver paths. Anyone who can reach the NDI source (or inject metadata toward a receiver) can influence GPIO channel state.

Treat the NDI network as a trusted production LAN. Do not expose NDI discovery or media traffic to untrusted networks without appropriate isolation (VLAN, firewall, NDI Bridge policy, etc.).

For deployment guidance see [README.md](README.md).
