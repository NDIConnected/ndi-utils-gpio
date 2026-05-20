# GPIO over NDI

WPF control panel that sends and receives **GPIO commands** over **NDI metadata** (8 channels, `GPO_1` … `GPO_8`).

## Features

- **Sender mode** — publish this PC as an NDI source; remote clients receive GPIO commands.
- **Receiver mode** — connect to a remote NDI source; LEDs show remote state, Fire sends upstream.
- Demo software disclaimer + NDI license shown during installation (Inno Setup).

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

## NDI Application Demo Software Disclaimer

This application is provided as a demonstration, proof-of-concept, or experimental software project and is shared publicly through GitHub for evaluation, testing, educational, and development purposes only.

By installing and using this software, you acknowledge and agree that:

* The application may contain bugs, incomplete features, instability, or unexpected behavior.
* The software is provided “AS IS”, without warranties of any kind, either express or implied.
* The author(s) and contributors assume no responsibility or liability for any damages, data loss, system instability, operational issues, or other consequences resulting from the installation or use of this software.
* The software is not intended for production, mission-critical, safety-critical, or commercial broadcast operations unless independently validated by the user.
* No technical support, maintenance, updates, or guarantees are provided.
* Use of this software is entirely at your own risk.

NDI® is a registered trademark of Vizrt NDI AB or its affiliates.
This project is an independent software project and is not officially supported by or affiliated with Vizrt unless explicitly stated otherwise.

By continuing the installation, you confirm that you have read, understood, and accepted these terms.
