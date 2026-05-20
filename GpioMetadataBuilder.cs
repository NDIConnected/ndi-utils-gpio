using System;
using System.Xml.Linq;

namespace GpioPanel;

internal static class GpioMetadataBuilder
{
    public static string BuildSingleChannel(string deviceId, string channelId, string state, int value)
    {
        var now = DateTimeOffset.UtcNow;

        var channel = new XElement("Channel",
            new XElement("Id", channelId),
            new XElement("Direction", "output"),
            new XElement("Action", "set"),
            new XElement("State", state),
            new XElement("Value", value),
            new XElement("DurationMs", 0),
            new XElement("TimestampUtc", now.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"))
        );

        var device = new XElement("Device",
            new XAttribute("id", deviceId),
            channel);

        var root = new XElement("ndi_metadata",
            new XAttribute("type", "gpio"),
            new XAttribute("version", "1.0"),
            device);

        return root.ToString(SaveOptions.DisableFormatting);
    }
}

