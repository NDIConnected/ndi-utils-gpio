# GPIO metadata over NDI (quick reference)

This project exchanges **8 GPIO channels** as **NDI metadata** frames (XML, UTF-8). The authoritative specification is **[GPIO-over-NDI-v1.0.pdf](../GPIO-over-NDI-v1.0.pdf)**.

## Transport

- NDI **metadata** frames (`NDIlib_frame_type_metadata`)
- Payload: XML document, single root element `ndi_metadata`
- Attribute `type` must be `gpio`
- Attribute `version` is `1.0` in this implementation

## Channel IDs

| UI channel | Metadata ID (TX) | Also accepted on RX |
|------------|------------------|---------------------|
| 1 | `GPO_1` | `button_1` |
| 2 | `GPO_2` | `button_2` |
| … | … | … |
| 8 | `GPO_8` | `button_8` |

This panel transmits IDs as **`GPO_1` … `GPO_8`**. The receiver parser also accepts `button_1` … `button_8`.

## XML structure

```xml
<ndi_metadata type="gpio" version="1.0">
  <Device id="gpio_panel_1">
    <Channel>
      <Id>GPO_1</Id>
      <Direction>output</Direction>
      <Action>set</Action>
      <State>on</State>
      <Value>1</Value>
      <DurationMs>0</DurationMs>
      <TimestampUtc>2026-05-20T14:00:00.000Z</TimestampUtc>
    </Channel>
  </Device>
</ndi_metadata>
```

See [example-gpio-command.xml](example-gpio-command.xml) for a copy-paste sample.

## Field semantics (this implementation)

| Element | TX (panel) | RX (panel) |
|---------|------------|------------|
| `Device/@id` | `gpio_panel_1` | Ignored for LED mapping |
| `Channel/Id` | `GPO_n` | Required |
| `Direction` | `output` | Ignored |
| `Action` | `set` | Ignored |
| `State` | `on` / `off` | `on`, `high`, `closed` → ON; `off`, `low`, `open` → OFF |
| `Value` | `1` / `0` | Used if `State` is missing (non-zero → ON) |
| `DurationMs` | `0` | Ignored |
| `TimestampUtc` | UTC ISO-8601 | Ignored |

## Routing in this application

| Mode | Role |
|------|------|
| **Sender** | Publishes an NDI source; metadata TX via `NDIlib_send_send_metadata`; can receive metadata back via `NDIlib_send_capture` |
| **Receiver** | Connects to a remote source; metadata RX via `NDIlib_recv_capture_v3`; metadata TX upstream via `NDIlib_recv_send_metadata` when Sender is off |

Sender has priority for **Fire** commands when both are active.

## Code references

- Build TX XML: `GpioMetadataBuilder.cs`
- Parse RX XML: `GpioMetadataParser.cs`
- UI / routing: `MainWindow.xaml.cs` (`DeviceId = "gpio_panel_1"`)

## Compatibility notes

- Third-party tools must send **`type="gpio"`** metadata or this panel will ignore the frame.
- For full normative details, edge cases, and future extensions, use **[GPIO-over-NDI-v1.0.pdf](../GPIO-over-NDI-v1.0.pdf)**.
