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

License/disclaimer RTF files are expected at:

`..\AAAA DOCS AAAA\disclaimerNDI.rtf`  
`..\AAAA DOCS AAAA\licenseNDI.rtf`

## Disclaimer

This application is demonstration / experimental software provided **as is**, without warranty. NDI® is a trademark of Vizrt NDI AB. This project is not officially affiliated with Vizrt.
