# Changelog

All notable changes to NDI GPIO Panel are documented here.

Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.2.1] — 2026-07

### Added
- Community docs aligned with other NDI utils samples: `SECURITY.md`, `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, `CHANGELOG.md`, GitHub PR template.
- `Processing.NDI.Lib.Licenses.txt` (NDI SDK third-party notices) shipped with the installer alongside the NDI runtime DLL.
- Root `THIRD-PARTY-LICENSES.txt` (hyphenated naming) matching commentary / intercom.

### Changed
- Repository renamed to **ndi-utils-gpio** (`NDIConnected/ndi-utils-gpio`).
- `INSTALLER-NOTICE.txt` references the NDI SDK license URL (`http://ndi.link/ndisdk_license`) and `Processing.NDI.Lib.Licenses.txt`.
- Installer packages license files under `{app}` and `{app}\Licenses\` consistently with sibling NDI utils projects.

## [1.2.0] — 2026-06

### Added
- NDI Discovery Server advertisers for local sender/receiver (`send_advertiser` / `recv_advertiser`).

### Changed
- MIT copyright holder updated to **Vizrt NDI AB**.
- Installer shows MIT `LICENSE` after the NDI SDK installer notice.

## [1.0.0] — earlier

### Added
- WPF control panel for GPIO over NDI metadata (`GPO_1` … `GPO_8`).
- Sender and receiver modes; metadata format documentation.
