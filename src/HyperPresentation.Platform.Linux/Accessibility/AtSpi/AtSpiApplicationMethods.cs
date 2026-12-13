// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Answers the methods and properties of <c>org.a11y.atspi.Application</c>, which only the root element has.</summary>
internal static class AtSpiApplicationMethods
{
    /// <summary>The version of the app, read once from the assembly.</summary>
    private static readonly string AppVersion = VersionText(typeof(AtSpiApplicationMethods).Assembly.GetName().Version);

    /// <summary>Gets the methods by name.</summary>
    internal static Dictionary<string, AtSpiMethod> Methods { get; } = new(StringComparer.Ordinal)
    {
        ["GetLocale"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyString(string.Empty),
        ["GetApplicationBusAddress"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyString(string.Empty),
    };

    /// <summary>Gets the properties by name.</summary>
    internal static Dictionary<string, AtSpiProperty> Properties { get; } = new(StringComparer.Ordinal)
    {
        ["ToolkitName"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(AtSpiNames.ToolkitName),
        [AtSpiNames.VersionProperty] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(AppVersion),
        ["AtspiVersion"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(AtSpiNames.ProtocolVersion),
        ["Id"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantInt32(Environment.ProcessId),
    };

    /// <summary>Writes an assembly version as the app version screen readers read.</summary>
    /// <param name="version">The version, or <see langword="null"/> when the assembly has none.</param>
    /// <returns>The version as text, or 0.</returns>
    internal static string VersionText(Version? version) => version?.ToString() ?? "0";
}
