using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace GpioPanel;

internal static class GpioMetadataParser
{
    /// <summary>
    /// Parses an NDI GPIO metadata XML string and returns a list of (channelId, stateOn) updates.
    /// </summary>
    public static List<(string ChannelId, bool StateOn)> ParseGpioStates(string xml, Action<string>? onError = null)
    {
        var result = new List<(string ChannelId, bool StateOn)>();
        XElement root;

        try
        {
            root = XElement.Parse(xml);
        }
        catch (Exception ex)
        {
            onError?.Invoke($"Parse error: {ex.Message}");
            return result;
        }

        if (!NameIs(root, "ndi_metadata"))
        {
            onError?.Invoke($"Unexpected root: {root.Name}");
            return result;
        }

        var typeAttr = (string?)root.Attribute("type");
        if (!string.Equals(typeAttr, "gpio", StringComparison.OrdinalIgnoreCase))
        {
            onError?.Invoke($"Wrong type attr: {typeAttr ?? "<null>"}");
            return result;
        }

        foreach (var device in ElementsByLocalName(root, "Device"))
        {
            foreach (var channel in ElementsByLocalName(device, "Channel"))
            {
                var id = ElementValue(channel, "Id");
                if (string.IsNullOrWhiteSpace(id))
                {
                    onError?.Invoke("Channel without Id");
                    continue;
                }

                bool stateOn = false;

                var stateElem = ElementValue(channel, "State");
                if (!string.IsNullOrEmpty(stateElem))
                {
                    var s = stateElem.Trim().ToLowerInvariant();
                    if (s is "on" or "high" or "closed")
                        stateOn = true;
                    else if (s is "off" or "low" or "open")
                        stateOn = false;
                }
                else
                {
                    var valueElem = ElementValue(channel, "Value");
                    if (int.TryParse(valueElem, out int v))
                        stateOn = v != 0;
                }

                result.Add((id.Trim(), stateOn));
            }
        }

        return result;
    }

    private static bool NameIs(XElement element, string expected) =>
        string.Equals(element.Name.LocalName, expected, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<XElement> ElementsByLocalName(XContainer container, string name)
    {
        foreach (var child in container.Elements())
        {
            if (child is XElement el && NameIs(el, name))
                yield return el;
        }
    }

    private static string? ElementValue(XElement parent, string name)
    {
        foreach (var el in parent.Elements())
        {
            if (NameIs(el, name))
                return el.Value;
        }

        return null;
    }
}
