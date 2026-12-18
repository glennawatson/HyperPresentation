// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>The AT-SPI Value interface, which readers use for sliders, spin boxes, progress bars and scroll bars.</summary>
public static class AtSpiValueMethods
{
    /// <summary>Gets the one property a reader may write.</summary>
    public static string CurrentValueProperty { get; } = "CurrentValue";

    /// <summary>Gets the interface's properties.</summary>
    public static Dictionary<string, AtSpiProperty> Properties { get; } = new(StringComparer.Ordinal)
    {
        ["MinimumValue"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantDouble(call.Node.Value?.Minimum ?? 0),
        ["MaximumValue"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantDouble(call.Node.Value?.Maximum ?? 0),
        ["MinimumIncrement"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantDouble(call.Node.Value?.Step ?? 0),
        [CurrentValueProperty] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantDouble(call.Node.Value?.Current ?? 0),
        ["Text"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantString(call.Node.Value?.Text ?? string.Empty),
    };
}
