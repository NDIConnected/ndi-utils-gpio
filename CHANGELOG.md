# Changelog

All notable changes to NDI GPIO Panel are documented here.

Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.3.2] — 2026-12

### Changed
- Scrollbars (activity log, source drop-down) use the dark UI style: thin rounded thumb, no arrow buttons, hover/drag highlight.

### Fixed
- Removed the light system-colored corner square between the vertical and horizontal scrollbars.

## [1.3.0] — 2026-12

### Added
- Redesigned UI: status pills in the title bar (sender / receiver), segmented Sender / Receiver selector, maximize button and native window snapping.
- GPIO channels shown as a 4×2 grid of pads with a glowing remote-state LED and a **Latch** switch per channel.
- Keyboard shortcuts **1–8** (top row or numpad) fire channels; momentary channels stay on while the key is held.
- Activity log with timestamps, **Copy** and **Clear**, capped at ~1000 lines.

### Changed
- Discovery Server URL is shared by Sender and Receiver and editable whenever both are stopped (previously locked at startup).
- Connection errors and hints are shown inline and in the log instead of modal dialogs.
- Background RX loops update the UI asynchronously (no blocking `Dispatcher.Invoke`).

### Fixed
- A momentary output no longer stays on when the mouse is released outside the button or the window loses focus.
- Switching a channel between momentary and latch while it is on now sends `off`.
- No crash when the installed NDI runtime lacks the Discovery advertiser API; a message is logged instead.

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
