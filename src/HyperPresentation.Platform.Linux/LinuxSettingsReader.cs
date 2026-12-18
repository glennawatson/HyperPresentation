// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux;

/// <summary>
/// Reads the messages of the desktop portals. The keys are those of
/// <c>https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.Settings.html</c>.
/// </summary>
public static class LinuxSettingsReader
{
    /// <summary>The settings namespace shared by every desktop.</summary>
    public static readonly string Appearance = "org.freedesktop.appearance";

    /// <summary>The settings namespace of GNOME's interface, which other desktops also answer.</summary>
    public static readonly string Interface = "org.gnome.desktop.interface";

    /// <summary>The portal's colour scheme that asks for light surfaces.</summary>
    private const uint PreferLight = 2;

    /// <summary>Reads the reply to <c>ReadAll</c>, of signature <c>a{sa{sv}}</c>.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="reader">The reader, at the start of the body.</param>
    /// <returns>The settings with what the reply told.</returns>
    public static LinuxSettings ReadAll(LinuxSettings settings, ref DBusMessageReader reader)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var spaces = reader.ReadDictionaryStart();
        while (reader.HasNext(spaces))
        {
            reader.AlignStruct();
            var space = reader.ReadStringUtf8();
            var keys = reader.ReadDictionaryStart();
            while (reader.HasNext(keys))
            {
                reader.AlignStruct();
                var key = reader.ReadStringUtf8();
                settings = ReadValue(settings, space, key, ref reader);
            }
        }

        return settings;
    }

    /// <summary>Reads the body of a <c>SettingChanged</c> signal, of signature <c>ssv</c>.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="reader">The reader, at the start of the body.</param>
    /// <returns>The settings with the change.</returns>
    public static LinuxSettings ReadChanged(LinuxSettings settings, ref DBusMessageReader reader)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var space = reader.ReadStringUtf8();
        var key = reader.ReadStringUtf8();
        return ReadValue(settings, space, key, ref reader);
    }

    /// <summary>Reads one setting's variant. A key or a type this does not know is passed over.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="space">The settings namespace, as UTF-8.</param>
    /// <param name="key">The key, as UTF-8.</param>
    /// <param name="reader">The reader, at the variant.</param>
    /// <returns>The settings with the value, or the same instance when the value changes nothing.</returns>
    public static LinuxSettings ReadValue(LinuxSettings settings, scoped ReadOnlySpan<byte> space, scoped ReadOnlySpan<byte> key, ref DBusMessageReader reader)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var signature = reader.ReadSignatureUtf8();
        if (Ascii.Equals(space, Appearance) && signature.SequenceEqual("u"u8))
        {
            return ApplyAppearance(settings, key, reader.ReadUInt32());
        }

        return Ascii.Equals(space, Interface) ? ReadInterface(settings, key, signature, ref reader) : Skip(settings, signature, ref reader);
    }

    /// <summary>Reads the body of a <c>PropertiesChanged</c> signal of the power profile monitor, of signature <c>sa{sv}as</c>.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="reader">The reader, at the start of the body.</param>
    /// <returns>The settings with the change, or as they were when the signal is of another interface.</returns>
    public static LinuxSettings ReadPropertiesChanged(LinuxSettings settings, ref DBusMessageReader reader)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!reader.ReadStringUtf8().SequenceEqual("org.freedesktop.portal.PowerProfileMonitor"u8))
        {
            return settings;
        }

        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            if (reader.ReadStringUtf8().SequenceEqual("power-saver-enabled"u8))
            {
                var saving = reader.ReadVariantBool();
                settings = saving == settings.PowerSaving ? settings : settings with { PowerSaving = saving };
            }
            else
            {
                reader.SkipValue(reader.ReadSignatureUtf8());
            }
        }

        return settings;
    }

    /// <summary>Reads the session state from the body of the inhibit portal's <c>StateChanged</c> signal, of signature <c>oa{sv}</c>.</summary>
    /// <param name="reader">The reader, at the start of the body.</param>
    /// <param name="session">Receives the monitor session's path.</param>
    /// <returns>The session state: 1 running, 2 asking to end, 3 ending, or 0 when the signal does not say.</returns>
    public static uint ReadSessionState(ref DBusMessageReader reader, out string session)
    {
        session = reader.ReadObjectPath();
        var state = 0U;
        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            var key = reader.ReadStringUtf8();
            var signature = reader.ReadSignatureUtf8();
            if (key.SequenceEqual("session-state"u8) && signature.SequenceEqual("u"u8))
            {
                state = reader.ReadUInt32();
            }
            else
            {
                reader.SkipValue(signature);
            }
        }

        return state;
    }

    /// <summary>Reads a key of GNOME's interface namespace.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="key">The key.</param>
    /// <param name="signature">The value's type.</param>
    /// <param name="reader">The reader, at the value.</param>
    /// <returns>The settings with the value.</returns>
    private static LinuxSettings ReadInterface(LinuxSettings settings, scoped ReadOnlySpan<byte> key, scoped ReadOnlySpan<byte> signature, ref DBusMessageReader reader)
    {
        if (key.SequenceEqual("text-scaling-factor"u8) && signature.SequenceEqual("d"u8))
        {
            var scale = reader.ReadDouble();
            return double.IsFinite(scale) && scale > 0 && BitConverter.DoubleToInt64Bits(scale) != BitConverter.DoubleToInt64Bits(settings.TextScale) ? settings with { TextScale = scale } : settings;
        }

        if (!key.SequenceEqual("enable-animations"u8) || !signature.SequenceEqual("b"u8))
        {
            return Skip(settings, signature, ref reader);
        }

        var off = !reader.ReadBool();
        return off == settings.AnimationsOff ? settings : settings with { AnimationsOff = off };
    }

    /// <summary>Passes over a value this does not know.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="signature">The value's type.</param>
    /// <param name="reader">The reader, at the value.</param>
    /// <returns>The settings as they were.</returns>
    private static LinuxSettings Skip(LinuxSettings settings, scoped ReadOnlySpan<byte> signature, ref DBusMessageReader reader)
    {
        reader.SkipValue(signature);
        return settings;
    }

    /// <summary>Applies a key of the shared appearance namespace.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    /// <returns>The settings with the value.</returns>
    private static LinuxSettings ApplyAppearance(LinuxSettings settings, scoped ReadOnlySpan<byte> key, uint value)
    {
        var on = value == 1;
        if (key.SequenceEqual("color-scheme"u8))
        {
            var theme = ThemeOf(value);
            return theme == settings.Theme ? settings : settings with { Theme = theme };
        }

        if (key.SequenceEqual("contrast"u8))
        {
            return on == settings.HighContrast ? settings : settings with { HighContrast = on };
        }

        return !key.SequenceEqual("reduced-motion"u8) || on == settings.ReducedMotion ? settings : settings with { ReducedMotion = on };
    }

    /// <summary>Reads the portal's colour scheme.</summary>
    /// <param name="scheme">The colour scheme.</param>
    /// <returns>The theme.</returns>
    private static SystemTheme ThemeOf(uint scheme)
    {
        if (scheme == 1)
        {
            return SystemTheme.Dark;
        }

        return scheme == PreferLight ? SystemTheme.Light : SystemTheme.Unknown;
    }
}
