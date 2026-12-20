// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Text;
using System.Runtime.CompilerServices;
using System.Text;
using HyperCodecs.Imaging;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// Reads a KDE colour scheme: a <c>.colors</c> file, or the <c>kdeglobals</c> file Plasma writes the chosen scheme into. The
/// text is read as UTF-8 bytes without making strings, and a role the file leaves out takes its colour from Breeze of the same
/// brightness, so any scheme gives a whole palette.
/// </summary>
public static class KdeColorScheme
{
    /// <summary>The colour sets a scheme names, in the order the reader keeps them.</summary>
    private const int SetCount = 7;

    /// <summary>The roles of one colour set, in the order of <see cref="ColorSet"/>.</summary>
    private const int RoleCount = 11;

    /// <summary>The luminance under which a window background makes the scheme dark.</summary>
    private const double DarkLuminance = 0.5;

    /// <summary>The bits the red channel is shifted by.</summary>
    private const int RedShift = 16;

    /// <summary>The bits the green channel is shifted by.</summary>
    private const int GreenShift = 8;

    /// <summary>The bits the alpha channel is shifted by.</summary>
    private const int AlphaShift = 24;

    /// <summary>The number of channels in an RGBA value.</summary>
    private const int Rgba = 4;

    /// <summary>The number of channels in an RGB value.</summary>
    private const int Rgb = 3;

    /// <summary>The hex digits of an RGB value.</summary>
    private const int HexRgb = 6;

    /// <summary>The hex digits of an ARGB value.</summary>
    private const int HexArgb = 8;

    /// <summary>The value in the colour table of a colour the scheme does not give: no 32-bit colour has it.</summary>
    private const ulong NotGiven = ulong.MaxValue;

    /// <summary>Gets the prefix of a group that holds a colour set.</summary>
    private static ReadOnlySpan<byte> ColorsPrefix => "Colors:"u8;

    /// <summary>Gets the group that holds the scheme's name.</summary>
    private static ReadOnlySpan<byte> GeneralGroup => "General"u8;

    /// <summary>Gets the key of the scheme's name.</summary>
    private static ReadOnlySpan<byte> NameKey => "Name"u8;

    /// <summary>Reads a scheme from the bytes of its file.</summary>
    /// <param name="utf8">The file's bytes.</param>
    /// <returns>The palette.</returns>
    public static ControlPalette Read(ReadOnlySpan<byte> utf8)
    {
        // Every colour, transparent black too, is a value a scheme can give, so a colour not given is one past them all.
        Span<ulong> colors = stackalloc ulong[SetCount * RoleCount];
        colors.Fill(NotGiven);
        var name = ReadInto(utf8, colors);
        var window = colors[0];
        var dark = window != NotGiven && ColorMath.Luminance((uint)window) < DarkLuminance;
        var fallback = BreezePalettes.For(dark);
        return new(
            name.IsEmpty ? fallback.Name : Encoding.UTF8.GetString(name),
            dark,
            SetOf(colors, SchemeGroup.Window, fallback.Window),
            SetOf(colors, SchemeGroup.Button, fallback.Button),
            SetOf(colors, SchemeGroup.View, fallback.View),
            SetOf(colors, SchemeGroup.Selection, fallback.Selection),
            SetOf(colors, SchemeGroup.Tooltip, fallback.Tooltip),
            SetOf(colors, SchemeGroup.Header, fallback.Header),
            SetOf(colors, SchemeGroup.Complementary, fallback.Complementary));
    }

    /// <summary>Reads a scheme from a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="palette">The palette, when the file could be read.</param>
    /// <returns><see langword="true"/> when the file was read.</returns>
    public static bool TryReadFile(string path, out ControlPalette palette)
    {
        palette = BreezePalettes.Light;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return false;
        }

        try
        {
            palette = Read(File.ReadAllBytes(path));
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Gets the path of the <c>kdeglobals</c> file that holds the scheme the user chose in Plasma.</summary>
    /// <returns>The path, or empty when there is no home folder to look in.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string UserGlobalsPath() =>
        UserGlobalsPath(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>Gets the path of the <c>kdeglobals</c> file under a configuration folder, or under the home folder's <c>.config</c>.</summary>
    /// <param name="config">The XDG configuration folder, or empty when unset.</param>
    /// <param name="home">The user's home folder, or empty when there is none.</param>
    /// <returns>The path, or empty when there is neither folder to look in.</returns>
    public static string UserGlobalsPath(string? config, string? home)
    {
        if (string.IsNullOrEmpty(config))
        {
            if (string.IsNullOrEmpty(home))
            {
                return string.Empty;
            }

            config = Path.Combine(home, ".config");
        }

        return Path.Combine(config, "kdeglobals");
    }

    /// <summary>Parses a colour value: <c>r,g,b</c>, <c>r,g,b,a</c>, <c>#rrggbb</c> or <c>#aarrggbb</c>.</summary>
    /// <param name="value">The value's bytes.</param>
    /// <param name="argb">The colour.</param>
    /// <returns><see langword="true"/> when the value is a colour.</returns>
    public static bool TryParseColor(ReadOnlySpan<byte> value, out uint argb)
    {
        value = value.Trim((byte)' ');
        argb = 0;
        if (value.IsEmpty)
        {
            return false;
        }

        return value[0] == (byte)'#' ? TryParseHex(value[1..], out argb) : TryParseChannels(value, out argb);
    }

    /// <summary>Reads every line of the file into the colour table.</summary>
    /// <param name="utf8">The file's bytes.</param>
    /// <param name="colors">The table, a row of roles for each set.</param>
    /// <returns>The scheme's name, or empty.</returns>
    private static ReadOnlySpan<byte> ReadInto(ReadOnlySpan<byte> utf8, Span<ulong> colors)
    {
        var group = SchemeGroup.None;
        var name = ReadOnlySpan<byte>.Empty;
        while (!utf8.IsEmpty)
        {
            var end = utf8.IndexOf((byte)'\n');
            var line = (end < 0 ? utf8 : utf8[..end]).TrimEnd((byte)'\r').Trim((byte)' ');
            utf8 = end < 0 ? ReadOnlySpan<byte>.Empty : utf8[(end + 1)..];
            if (line.IsEmpty || line[0] == (byte)'#' || line[0] == (byte)';')
            {
                continue;
            }

            if (line[0] == (byte)'[')
            {
                group = GroupOf(line);
                continue;
            }

            name = ReadEntry(line, group, colors, name);
        }

        return name;
    }

    /// <summary>Reads one <c>key=value</c> line.</summary>
    /// <param name="line">The line.</param>
    /// <param name="group">The group the line is in.</param>
    /// <param name="colors">The colour table.</param>
    /// <param name="name">The name read so far.</param>
    /// <returns>The name, changed when the line names the scheme.</returns>
    private static ReadOnlySpan<byte> ReadEntry(ReadOnlySpan<byte> line, SchemeGroup group, Span<ulong> colors, ReadOnlySpan<byte> name)
    {
        var equals = line.IndexOf((byte)'=');
        if (equals <= 0 || group == SchemeGroup.None)
        {
            return name;
        }

        var key = line[..equals].TrimEnd((byte)' ');
        var value = line[(equals + 1)..];
        if (group == SchemeGroup.General)
        {
            return key.SequenceEqual(NameKey) ? value.Trim((byte)' ') : name;
        }

        var role = RoleOf(key);
        if (role >= 0 && TryParseColor(value, out var argb))
        {
            colors[(((int)group - 1) * RoleCount) + role] = argb;
        }

        return name;
    }

    /// <summary>Works out which group a <c>[...]</c> line opens.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The group, or <see cref="SchemeGroup.None"/> for one the reader skips.</returns>
    private static SchemeGroup GroupOf(ReadOnlySpan<byte> line)
    {
        var close = line.IndexOf((byte)']');
        var title = close < 0 ? line[1..] : line[1..close];
        if (title.SequenceEqual(GeneralGroup))
        {
            return SchemeGroup.General;
        }

        return title.StartsWith(ColorsPrefix) ? SetGroupOf(title[ColorsPrefix.Length..]) : SchemeGroup.None;
    }

    /// <summary>Works out which colour set a <c>Colors:</c> group holds.</summary>
    /// <param name="set">The set's name.</param>
    /// <returns>The group, or <see cref="SchemeGroup.None"/>.</returns>
    private static SchemeGroup SetGroupOf(ReadOnlySpan<byte> set) => set switch
    {
        _ when set.SequenceEqual("Window"u8) => SchemeGroup.Window,
        _ when set.SequenceEqual("Button"u8) => SchemeGroup.Button,
        _ when set.SequenceEqual("View"u8) => SchemeGroup.View,
        _ when set.SequenceEqual("Selection"u8) => SchemeGroup.Selection,
        _ when set.SequenceEqual("Tooltip"u8) => SchemeGroup.Tooltip,
        _ when set.SequenceEqual("Header"u8) => SchemeGroup.Header,
        _ when set.SequenceEqual("Complementary"u8) => SchemeGroup.Complementary,
        _ => SchemeGroup.None,
    };

    /// <summary>Works out which role a key names.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The role's place in <see cref="ColorSet"/>, or -1 for a key the reader skips.</returns>
    private static int RoleOf(ReadOnlySpan<byte> key)
    {
        var roles = SchemeRoles.Keys;
        for (var i = 0; i < roles.Length; i++)
        {
            if (key.SequenceEqual(roles[i]))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Builds one colour set from its row of the table, taking missing roles from the fallback.</summary>
    /// <param name="colors">The table.</param>
    /// <param name="set">The set's group.</param>
    /// <param name="fallback">The set to take missing roles from.</param>
    /// <returns>The set.</returns>
    private static ColorSet SetOf(ReadOnlySpan<ulong> colors, SchemeGroup set, in ColorSet fallback)
    {
        var row = colors.Slice(((int)set - 1) * RoleCount, RoleCount);
        return new(
            Or(row, SchemeRoles.Background, fallback.Background),
            Or(row, SchemeRoles.AlternateBackground, fallback.AlternateBackground),
            Or(row, SchemeRoles.Foreground, fallback.Foreground),
            Or(row, SchemeRoles.InactiveForeground, fallback.InactiveForeground),
            Or(row, SchemeRoles.ActiveForeground, fallback.ActiveForeground),
            Or(row, SchemeRoles.LinkForeground, fallback.LinkForeground),
            Or(row, SchemeRoles.NegativeForeground, fallback.NegativeForeground),
            Or(row, SchemeRoles.NeutralForeground, fallback.NeutralForeground),
            Or(row, SchemeRoles.PositiveForeground, fallback.PositiveForeground),
            Or(row, SchemeRoles.FocusDecoration, fallback.FocusDecoration),
            Or(row, SchemeRoles.HoverDecoration, fallback.HoverDecoration));
    }

    /// <summary>Gets a colour from a row, or the fallback when the file did not give it.</summary>
    /// <param name="row">The row.</param>
    /// <param name="role">The role.</param>
    /// <param name="fallback">The fallback colour.</param>
    /// <returns>The colour.</returns>
    private static uint Or(ReadOnlySpan<ulong> row, int role, uint fallback) => row[role] == NotGiven ? fallback : (uint)row[role];

    /// <summary>Parses comma separated decimal channels.</summary>
    /// <param name="value">The value.</param>
    /// <param name="argb">The colour.</param>
    /// <returns><see langword="true"/> when the value holds three or four channels of 0 to 255.</returns>
    private static bool TryParseChannels(ReadOnlySpan<byte> value, out uint argb)
    {
        argb = 0;
        Span<uint> channels = stackalloc uint[Rgba];
        var count = 0;
        while (!value.IsEmpty && count < Rgba)
        {
            var comma = value.IndexOf((byte)',');
            var part = (comma < 0 ? value : value[..comma]).Trim((byte)' ');
            if (!Utf8Parser.TryParse(part, out byte channel, out var used) || used != part.Length)
            {
                return false;
            }

            channels[count] = channel;
            count++;
            value = comma < 0 ? ReadOnlySpan<byte>.Empty : value[(comma + 1)..];
        }

        if (count < Rgb || !value.IsEmpty)
        {
            return false;
        }

        var alpha = count == Rgba ? channels[Rgb] : byte.MaxValue;
        argb = (alpha << AlphaShift) | (channels[0] << RedShift) | (channels[1] << GreenShift) | channels[2];
        return true;
    }

    /// <summary>Parses hex digits after a <c>#</c>.</summary>
    /// <param name="digits">The digits.</param>
    /// <param name="argb">The colour.</param>
    /// <returns><see langword="true"/> when the digits are six or eight hex digits.</returns>
    private static bool TryParseHex(ReadOnlySpan<byte> digits, out uint argb)
    {
        argb = 0;
        if ((digits.Length != HexRgb && digits.Length != HexArgb) || !Utf8Parser.TryParse(digits, out uint value, out var used, 'X') || used != digits.Length)
        {
            return false;
        }

        argb = digits.Length == HexRgb ? ColorMath.Opaque | value : value;
        return true;
    }
}
