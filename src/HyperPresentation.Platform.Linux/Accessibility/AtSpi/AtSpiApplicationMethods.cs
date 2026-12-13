// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Answers the methods and properties of <c>org.a11y.atspi.Application</c>, which only the root element has.</summary>
public static class AtSpiApplicationMethods
{
    /// <summary>Gets the methods by name.</summary>
    public static Dictionary<string, AtSpiMethod> Methods { get; } = new(StringComparer.Ordinal)
    {
        ["GetLocale"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyString(string.Empty),
        ["GetApplicationBusAddress"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyString(string.Empty),
    };

    /// <summary>Gets the properties by name.</summary>
    public static Dictionary<string, AtSpiProperty> Properties { get; } = new(StringComparer.Ordinal)
    {
        ["ToolkitName"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(AtSpiNames.ToolkitName),
        [AtSpiNames.VersionProperty] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(ToolkitVersion.Text),
        ["AtspiVersion"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(AtSpiNames.ProtocolVersion),
        ["Id"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantInt32(Environment.ProcessId),
    };
}
