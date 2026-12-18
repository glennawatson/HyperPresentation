// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Tests.DBus;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzzes reading the desktop's settings from D-Bus bodies, well made and damaged.</summary>
public sealed class LinuxSettingsReaderFuzzTests
{
    /// <summary>The most settings of one body.</summary>
    private const int MostSettings = 8;

    /// <summary>The most bytes of a body made up of anything.</summary>
    private const int MostBytes = 96;

    /// <summary>The most bytes changed in a damaged body.</summary>
    private const int MostDamage = 6;

    /// <summary>The kinds of value a setting is written as: an unsigned number, a boolean, a double and text.</summary>
    private const int Kinds = 4;

    /// <summary>A setting written as an unsigned number.</summary>
    private const int Unsigned = 0;

    /// <summary>A setting written as a boolean.</summary>
    private const int Boolean = 1;

    /// <summary>A setting written as a double.</summary>
    private const int Number = 2;

    /// <summary>The colour scheme that asks for light colours.</summary>
    private const uint PreferLight = 2;

    /// <summary>The number of values a boolean has.</summary>
    private const uint Truths = 2;

    /// <summary>The ways a body is read.</summary>
    private const int Ways = 4;

    /// <summary>The largest number a setting holds in these runs.</summary>
    private const uint Largest = 4;

    /// <summary>The namespaces a setting is sent under.</summary>
    private static readonly string[] Spaces = [LinuxSettingsReader.Appearance, LinuxSettingsReader.Interface, "org.example"];

    /// <summary>The keys a setting has.</summary>
    private static readonly string[] Keys = ["color-scheme", "contrast", "reduced-motion", "text-scaling-factor", "enable-animations", "accent-color"];

    /// <summary>Makes one setting.</summary>
    private static readonly Gen<Setting> AnySetting =
        Gen.Select(Gen.Int[0, 2], Gen.Int[0, 5], Gen.Int[0, Kinds - 1], Gen.UInt[0, Largest])
            .Select(static (space, key, kind, value) => new Setting(Spaces[space], Keys[key], kind, value));

    /// <summary>Fuzzes every reply of settings: each one the monitor knows changes what it names, and the others change nothing.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnySettings_AreReadAsTheyAreNamed() =>
        Gen.Select(AnySetting.Array[0, MostSettings], Gen.Bool).Sample(
            static (settings, bigEndian) =>
            {
                var expected = settings.Aggregate(LinuxSettings.Unknown, Apply);
                var reader = new DBusMessageReader(All(settings, bigEndian), 0, bigEndian);
                var all = LinuxSettingsReader.ReadAll(LinuxSettings.Unknown, ref reader);
                var one = LinuxSettings.Unknown;
                foreach (var setting in settings)
                {
                    var changed = new DBusMessageReader(Changed(setting, bigEndian), 0, bigEndian);
                    one = LinuxSettingsReader.ReadChanged(one, ref changed);
                }

                return all == expected && one == expected;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the power saver and the session's state among other properties of any number.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyProperties_GiveTheOneAskedFor() =>
        Gen.Select(Gen.Bool, Gen.Bool, Gen.UInt[0, Largest], Gen.Int[0, MostSettings], Gen.Bool).Sample(
            static (owned, saving, state, others, bigEndian) =>
            {
                var properties = new WireBuilder(bigEndian);
                properties.String(owned ? "org.freedesktop.portal.PowerProfileMonitor" : "org.example");
                var list = properties.ArrayStart(DBusProtocol.StructAlignment);
                Others(properties, others);
                Entry(properties, "power-saver-enabled", "b");
                properties.UInt32(saving ? 1U : 0U);
                properties.ArrayEnd(list);
                var reader = new DBusMessageReader(properties.ToBytes(), 0, bigEndian);
                var read = LinuxSettingsReader.ReadPropertiesChanged(LinuxSettings.Unknown, ref reader);

                var session = new WireBuilder(bigEndian);
                session.String("/session/one");
                var entries = session.ArrayStart(DBusProtocol.StructAlignment);
                Others(session, others);
                Entry(session, "session-state", "u");
                session.UInt32(state);
                session.ArrayEnd(entries);
                var sessionReader = new DBusMessageReader(session.ToBytes(), 0, bigEndian);
                var heard = LinuxSettingsReader.ReadSessionState(ref sessionReader, out var path);

                return read.PowerSaving == (owned && saving) && heard == state && path == "/session/one";
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes bodies of any bytes and damaged ones: each reads, or is refused as data that cannot be read.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyBytes_AreReadOrRefused() =>
        Gen.Select(Gen.Byte.Array[0, MostBytes], AnySetting.Array[1, MostSettings], Gen.Select(Gen.Int[0, int.MaxValue], Gen.Byte).Array[1, MostDamage], Gen.Bool).Sample(
            static (noise, settings, damage, bigEndian) =>
            {
                var damaged = All(settings, bigEndian);
                foreach (var (at, value) in damage)
                {
                    damaged[at % damaged.Length] = value;
                }

                return ReadsOrRefuses(noise, bigEndian) && ReadsOrRefuses(damaged, bigEndian);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Reads a body each way there is.</summary>
    /// <param name="body">The bytes.</param>
    /// <param name="bigEndian">The order of their numbers.</param>
    /// <returns><see langword="true"/> when each way read it or refused it as bad data.</returns>
    private static bool ReadsOrRefuses(byte[] body, bool bigEndian)
    {
        for (var way = 0; way < Ways; way++)
        {
            try
            {
                var reader = new DBusMessageReader(body, 0, bigEndian);
                _ = way switch
                {
                    0 => LinuxSettingsReader.ReadAll(LinuxSettings.Unknown, ref reader),
                    1 => LinuxSettingsReader.ReadChanged(LinuxSettings.Unknown, ref reader),
                    Ways - 1 - 1 => LinuxSettingsReader.ReadPropertiesChanged(LinuxSettings.Unknown, ref reader),
                    _ => LinuxSettings.Unknown with { TextScale = LinuxSettingsReader.ReadSessionState(ref reader, out _) },
                };
            }
            catch (InvalidDataException)
            {
                // Refused.
            }
        }

        return true;
    }

    /// <summary>Writes the reply that lists settings, each in a namespace of its own.</summary>
    /// <param name="settings">The settings.</param>
    /// <param name="bigEndian">The order of numbers.</param>
    /// <returns>The body.</returns>
    private static byte[] All(Setting[] settings, bool bigEndian)
    {
        var builder = new WireBuilder(bigEndian);
        var spaces = builder.ArrayStart(DBusProtocol.StructAlignment);
        foreach (var setting in settings)
        {
            builder.Pad(DBusProtocol.StructAlignment);
            builder.String(setting.Space);
            var keys = builder.ArrayStart(DBusProtocol.StructAlignment);
            builder.Pad(DBusProtocol.StructAlignment);
            builder.String(setting.Key);
            Value(builder, setting);
            builder.ArrayEnd(keys);
        }

        builder.ArrayEnd(spaces);
        return builder.ToBytes();
    }

    /// <summary>Writes the signal of one changed setting.</summary>
    /// <param name="setting">The setting.</param>
    /// <param name="bigEndian">The order of numbers.</param>
    /// <returns>The body.</returns>
    private static byte[] Changed(Setting setting, bool bigEndian)
    {
        var builder = new WireBuilder(bigEndian);
        builder.String(setting.Space);
        builder.String(setting.Key);
        Value(builder, setting);
        return builder.ToBytes();
    }

    /// <summary>Writes a setting's value with its signature.</summary>
    /// <param name="builder">The body.</param>
    /// <param name="setting">The setting.</param>
    private static void Value(WireBuilder builder, Setting setting)
    {
        switch (setting.Kind)
        {
            case Unsigned:
            {
                builder.Signature("u");
                builder.UInt32(setting.Value);
                break;
            }

            case Boolean:
            {
                builder.Signature("b");
                builder.UInt32(setting.Value % Truths);
                break;
            }

            case Number:
            {
                builder.Signature("d");
                builder.UInt64(BitConverter.DoubleToUInt64Bits(setting.Value));
                break;
            }

            default:
            {
                builder.Signature("s");
                builder.String("text");
                break;
            }
        }
    }

    /// <summary>Writes entries nothing reads.</summary>
    /// <param name="builder">The body.</param>
    /// <param name="count">How many.</param>
    private static void Others(WireBuilder builder, int count)
    {
        for (var i = 0; i < count; i++)
        {
            Entry(builder, "other", "s");
            builder.String("value");
        }
    }

    /// <summary>Writes a dictionary entry's name and its value's signature.</summary>
    /// <param name="builder">The body.</param>
    /// <param name="name">The entry's name.</param>
    /// <param name="signature">The value's type.</param>
    private static void Entry(WireBuilder builder, string name, string signature)
    {
        builder.Pad(DBusProtocol.StructAlignment);
        builder.String(name);
        builder.Signature(signature);
    }

    /// <summary>Says what one setting does to the settings, as the portal and GNOME document their keys.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="setting">The setting.</param>
    /// <returns>The settings after it.</returns>
    private static LinuxSettings Apply(LinuxSettings settings, Setting setting)
    {
        if (setting.Space == LinuxSettingsReader.Appearance)
        {
            return setting.Kind == Unsigned ? ApplyAppearance(settings, setting) : settings;
        }

        return setting.Space == LinuxSettingsReader.Interface ? ApplyInterface(settings, setting) : settings;
    }

    /// <summary>Says what one of the shared appearance settings does.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="setting">The setting.</param>
    /// <returns>The settings after it.</returns>
    private static LinuxSettings ApplyAppearance(LinuxSettings settings, Setting setting) => setting.Key switch
    {
        "color-scheme" => settings with { Theme = setting.Value switch { 1 => SystemTheme.Dark, PreferLight => SystemTheme.Light, _ => SystemTheme.Unknown } },
        "contrast" => settings with { HighContrast = setting.Value == 1 },
        "reduced-motion" => settings with { ReducedMotion = setting.Value == 1 },
        _ => settings,
    };

    /// <summary>Says what one of GNOME's interface settings does.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="setting">The setting.</param>
    /// <returns>The settings after it.</returns>
    private static LinuxSettings ApplyInterface(LinuxSettings settings, Setting setting)
    {
        if (setting.Key == "text-scaling-factor" && setting.Kind == Number)
        {
            return setting.Value == 0 ? settings : settings with { TextScale = setting.Value };
        }

        return setting.Key == "enable-animations" && setting.Kind == Boolean ? settings with { AnimationsOff = setting.Value % Truths == 0 } : settings;
    }

    /// <summary>One setting as it is sent.</summary>
    /// <param name="Space">The namespace.</param>
    /// <param name="Key">The key.</param>
    /// <param name="Kind">Which type the value is.</param>
    /// <param name="Value">The number the value holds.</param>
    private sealed record Setting(string Space, string Key, int Kind, uint Value);
}
