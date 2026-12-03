# NDI GPIO Panel

> **Sample / reference software.** NDI GPIO Panel is an MIT-licensed community sample, **not officially supported** as a production product. GPIO commands travel over **NDI metadata** with **no authentication**. See [SECURITY.md](SECURITY.md) before deploying on shared networks.

WPF control panel that sends and receives **GPIO commands** over **NDI metadata** (8 channels, `GPO_1` … `GPO_8`).

**Version:** 1.3.2  
**Platform:** Windows 10/11 x64  
**.NET:** 8.0  
**Status:** Sample / R&D release  
**Repository:** [NDIConnected/ndi-utils-gpio](https://github.com/NDIConnected/ndi-utils-gpio)

---

## Metadata format

GPIO state is carried in NDI **metadata** XML (`type="gpio"`, version `1.0`). Each command targets a channel `GPO_1` … `GPO_8` with `State` `on`/`off` (or numeric `Value`).

| Resource | Description |
|----------|-------------|
| **[GPIO-over-NDI-v1.0.pdf](GPIO-over-NDI-v1.0.pdf)** | Full specification (normative) |
| **[docs/METADATA.md](docs/METADATA.md)** | Quick reference for integrators |
| **[docs/example-gpio-command.xml](docs/example-gpio-command.xml)** | Minimal TX example |

---

## Features

- **Sender mode** — publish this PC as an NDI source; remote clients receive GPIO commands.
- **Receiver mode** — connect to a remote NDI source; LEDs show remote state, Fire sends upstream.
- **NDI Discovery Server** — local sender/receiver are announced when active (`send_advertiser` / `recv_advertiser`) so remote tools can monitor and control connections (port 5959 by default).
- Installer notice (NDI SDK bundling) and MIT license shown during installation (Inno Setup).

---

## Requirements

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (or self-contained build / installer dependency)
- [NDI SDK](https://ndi.video/) — place `Processing.NDI.Lib.x64.dll` where the project expects it (see `NDIGpioPanel.csproj`)

---

## Build

```powershell
dotnet build NDIGpioPanel.sln -c Release -p:Platform=x64
```

Run: `bin\x64\Release\net8.0-windows\NDIGpioPanel.exe`

---

## Installer

Requires [Inno Setup 6](https://jrsoftware.org/isinfo.php). Build the app first, then:

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" installer\NDIGpioPanel.iss
```

The installer shows [INSTALLER-NOTICE.txt](INSTALLER-NOTICE.txt) (NDI SDK runtime and trademark notice), then the [MIT License](LICENSE). Installed copies include [THIRD-PARTY-LICENSES.txt](THIRD-PARTY-LICENSES.txt) and [Processing.NDI.Lib.Licenses.txt](Processing.NDI.Lib.Licenses.txt).

---

## Documentation

| Doc | Purpose |
|-----|---------|
| [SECURITY.md](SECURITY.md) | Sample notice, NDI network trust model, vulnerability reporting |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Build, PRs, issue reporting |
| [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) | Contributor Covenant |
| [CHANGELOG.md](CHANGELOG.md) | Release history |

---

## License

MIT License — Copyright (c) 2026 Vizrt NDI AB. See [LICENSE](LICENSE) (also in `Licenses/LICENSE`).

Third-party components are listed in [THIRD-PARTY-LICENSES.txt](THIRD-PARTY-LICENSES.txt). When redistributing the NDI runtime DLL, also include [Processing.NDI.Lib.Licenses.txt](Processing.NDI.Lib.Licenses.txt) (NDI SDK third-party notices). The NDI logo and NDI® trademark are **not** covered by MIT; see those files for redistribution and trademark notes.

Contributing: [CONTRIBUTING.md](CONTRIBUTING.md). Code of conduct: [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). Security: [SECURITY.md](SECURITY.md).
