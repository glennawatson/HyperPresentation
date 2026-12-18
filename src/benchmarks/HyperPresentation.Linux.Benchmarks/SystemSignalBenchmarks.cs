// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures reading the desktop's signals about its settings, and a Wayland window's states.</summary>
public class SystemSignalBenchmarks
{
    /// <summary>The portal's colour scheme that asks for light surfaces.</summary>
    private const uint PreferLight = 2;

    /// <summary>The notices a changed setting is told through.</summary>
    private readonly SystemNotices _notices = new(SystemPreferences.Unknown);

    /// <summary>The body of a setting that is not one the monitor follows.</summary>
    private byte[] _other = [];

    /// <summary>The body that asks for dark surfaces.</summary>
    private byte[] _dark = [];

    /// <summary>The body that asks for light surfaces.</summary>
    private byte[] _light = [];

    /// <summary>The settings read so far.</summary>
    private LinuxSettings _settings = LinuxSettings.Unknown;

    /// <summary>Whether the next change asks for dark surfaces.</summary>
    private bool _next;

    /// <summary>Writes the signals' bodies.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _other = Changed("org.gnome.desktop.interface", "font-name", 'u', 1);
        _dark = Changed(LinuxSettingsReader.Appearance, "color-scheme", 'u', 1);
        _light = Changed(LinuxSettingsReader.Appearance, "color-scheme", 'u', PreferLight);
    }

    /// <summary>Releases the notices.</summary>
    [GlobalCleanup]
    public void Cleanup() => _notices.Dispose();

    /// <summary>A setting nothing follows changes.</summary>
    /// <returns>Whether anything changed.</returns>
    [Benchmark]
    public bool UnfollowedSetting() => Apply(_other);

    /// <summary>The colour scheme changes.</summary>
    /// <returns>Whether anything changed.</returns>
    [Benchmark]
    public bool ChangedTheme()
    {
        _next = !_next;
        return Apply(_next ? _dark : _light);
    }

    /// <summary>A window's states are read from a configure event's values.</summary>
    /// <returns>The states.</returns>
    [Benchmark]
    public WindowStates ToplevelStates() =>
        WaylandToplevelStates.Add(WaylandToplevelStates.Add(WindowStates.None, WaylandToplevelStates.Activated), WaylandToplevelStates.Suspended);

    /// <summary>Writes the body of a changed setting, little-endian, holding a number.</summary>
    /// <param name="space">The namespace.</param>
    /// <param name="setting">The setting's name.</param>
    /// <param name="type">The value's type code.</param>
    /// <param name="value">The value.</param>
    /// <returns>The body.</returns>
    private static byte[] Changed(string space, string setting, char type, uint value)
    {
        var body = new List<byte>();
        Text(body, space);
        Text(body, setting);
        body.AddRange([1, (byte)type, 0]);
        Number(body, value);
        return [.. body];
    }

    /// <summary>Writes a string.</summary>
    /// <param name="body">The body.</param>
    /// <param name="value">The string.</param>
    private static void Text(List<byte> body, string value)
    {
        Number(body, (uint)value.Length);
        body.AddRange(Encoding.ASCII.GetBytes(value));
        body.Add(0);
    }

    /// <summary>Writes a number on its boundary.</summary>
    /// <param name="body">The body.</param>
    /// <param name="value">The number.</param>
    private static void Number(List<byte> body, uint value)
    {
        while (body.Count % sizeof(uint) != 0)
        {
            body.Add(0);
        }

        Span<byte> bytes = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        body.AddRange(bytes);
    }

    /// <summary>Does what the monitor does with a changed setting.</summary>
    /// <param name="body">The signal's body.</param>
    /// <returns>Whether anything changed.</returns>
    private bool Apply(byte[] body)
    {
        var reader = new DBusMessageReader(body, 0, false);
        var settings = LinuxSettingsReader.ReadChanged(_settings, ref reader);
        if (ReferenceEquals(settings, _settings))
        {
            return false;
        }

        _settings = settings;
        _notices.Update(settings.ToPreferences(string.Empty));
        return true;
    }
}
