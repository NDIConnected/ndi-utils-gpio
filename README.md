# GPIO over NDI

WPF control panel that sends and receives **GPIO commands** over **NDI metadata** (8 channels, `GPO_1` … `GPO_8`).

## Metadata format

GPIO state is carried in NDI **metadata** XML (`type="gpio"`, version `1.0`). Each command targets a channel `GPO_1` … `GPO_8` with `State` `on`/`off` (or numeric `Value`).

| Resource | Description |
|----------|-------------|
| **[GPIO-over-NDI-v1.0.pdf](GPIO-over-NDI-v1.0.pdf)** | Full specification (normative) |
| **[docs/METADATA.md](docs/METADATA.md)** | Quick reference for integrators |
| **[docs/example-gpio-command.xml](docs/example-gpio-command.xml)** | Minimal TX example |

## Features

- **Sender mode** — publish this PC as an NDI source; remote clients receive GPIO commands.
- **Receiver mode** — connect to a remote NDI source; LEDs show remote state, Fire sends upstream.
- **NDI Discovery Server** — local sender/receiver are announced when active (`send_advertiser` / `recv_advertiser`) so remote tools can monitor and control connections (port 5959 by default).
- Installer notice (NDI SDK bundling) and MIT license shown during installation (Inno Setup).

## Requirements

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- [NDI SDK](https://www.ndi.tv/sdk/) — place `Processing.NDI.Lib.x64.dll` in the parent `CODE` folder (see `NDIGpioPanel.csproj`)

## Build

```powershell
dotnet build NDIGpioPanel.csproj -c Release -p:Platform=x64
```

Run: `bin\x64\Release\net8.0-windows\NDIGpioPanel.exe`

## Installer

Requires [Inno Setup 6](https://jrsoftware.org/isinfo.php). Build the app first, then:

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" installer\NDIGpioPanel.iss
```

The installer shows [INSTALLER-NOTICE.txt](INSTALLER-NOTICE.txt) (NDI SDK runtime and trademark notice), then the [MIT License](LICENSE). Installed copies are placed under `{app}\Licenses\` together with [installer/THIRD_PARTY_LICENSES.txt](installer/THIRD_PARTY_LICENSES.txt).

## License

Application source code is licensed under the [MIT License](LICENSE).

The NDI SDK runtime (`Processing.NDI.Lib.x64.dll`) is **not** covered by MIT; use is subject to [Vizrt NDI AB](https://ndi.video) SDK terms. See [INSTALLER-NOTICE.txt](INSTALLER-NOTICE.txt) for the full installer notice.

NDI® is a registered trademark of Vizrt NDI AB. This project is independent sample software and is not officially supported by Vizrt unless explicitly stated otherwise.
