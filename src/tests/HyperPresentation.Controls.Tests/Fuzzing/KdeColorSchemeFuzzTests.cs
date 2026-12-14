// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the KDE colour scheme reader against schemes written from a model, and against any bytes at all.</summary>
public sealed class KdeColorSchemeFuzzTests
{
    /// <summary>The most bytes of a random file.</summary>
    private const int MostBytes = 600;

    /// <summary>The luminance under which a window background makes a scheme dark, from the reader's documentation.</summary>
    private const double DarkLuminance = 0.5;

    /// <summary>The longest colour text.</summary>
    private const int MostColor = 14;

    /// <summary>The colour sets of a scheme, as KDE names their groups, in the order of the palette's sets.</summary>
    private static readonly string[] Sets = ["Window", "Button", "View", "Selection", "Tooltip", "Header", "Complementary"];

    /// <summary>The keys of a colour set, as KDE writes them, in the order of <see cref="ColorSet"/>.</summary>
    private static readonly string[] Roles =
    [
        "BackgroundNormal", "BackgroundAlternate", "ForegroundNormal", "ForegroundInactive", "ForegroundActive", "ForegroundLink",
        "ForegroundNegative", "ForegroundNeutral", "ForegroundPositive", "DecorationFocus", "DecorationHover",
    ];

    /// <summary>Lines a scheme may hold that give no colour.</summary>
    private static readonly string[] Noise =
    [
        "# a comment", "; another comment", string.Empty, "   ", "[Colors:Unknown]", "[WM]", "activeBackground=1,2,3", "Unknown=4,5,6",
        "BackgroundNormal", "=1,2,3", "[KDE]", "contrast=4",
    ];

    /// <summary>How a colour is written.</summary>
    private enum ColorFormat
    {
        /// <summary><c>r,g,b</c>, for an opaque colour.</summary>
        Channels = 0,

        /// <summary><c>r,g,b,a</c>.</summary>
        ChannelsWithAlpha = 1,

        /// <summary><c>#rrggbb</c>, for an opaque colour.</summary>
        Hex = 2,

        /// <summary><c>#aarrggbb</c>.</summary>
        HexWithAlpha = 3,
    }

    /// <summary>What state a file is in.</summary>
    private enum FileState
    {
        /// <summary>No path is given.</summary>
        Unnamed = 0,

        /// <summary>There is no such file.</summary>
        Missing = 1,

        /// <summary>Another stream holds it.</summary>
        Locked = 2,

        /// <summary>Nobody may read it.</summary>
        Forbidden = 3,

        /// <summary>It can be read.</summary>
        Readable = 4,
    }

    /// <summary>Gets a colour: mostly opaque, sometimes any, with transparent black on purpose.</summary>
    private static Gen<uint> Colors { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.UInt.Select(static value => value | 0xFF000000)),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Const(0U), Gen.UInt)));

    /// <summary>Gets one entry of a scheme: which set and role, its colour, and how it is written.</summary>
    private static Gen<(int Set, int Role, uint Color, ColorFormat Format, bool Spaced)> Entries { get; } =
        Gen.Select(Gen.Int[0, Sets.Length - 1], Gen.Int[0, Roles.Length - 1], Colors, Gen.Enum<ColorFormat>(), Gen.Bool);

    /// <summary>Verifies that a scheme written with any of the colours, in any format, among lines that give none, reads back as those colours over the fallback palette.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Read_GivesTheColoursAFileWrites()
    {
        var checkedCases = 0;
        var cases = Gen.Select(Entries.Array[0, Sets.Length * Roles.Length], Gen.OneOf(Noise).Array[0, Sets.Length], Gen.String.Null(), Gen.Bool);
        cases.Sample(
            (entries, noise, name, crlf) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var read = KdeColorScheme.Read(Encoding.UTF8.GetBytes(Write(entries, noise, name, crlf ? "\r\n" : "\n")));
                return read == Expected(entries, name);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any bytes, of a scheme or not, read as a palette without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Read_AnyBytes_GivesAPalette()
    {
        var checkedCases = 0;
        var schemeLike = Gen.Char["[]#;=,: \r\nColorsWindowViewBackgroundNormal0123456789abcdefABCDEF"].Array[0, MostBytes].Select(Encoding.UTF8.GetBytes);
        Gen.Frequency((FuzzCounts.Common, schemeLike), (FuzzCounts.Rare, Gen.Byte.Array[0, MostBytes])).Sample(
            bytes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return KdeColorScheme.Read(bytes) is { Name: not null };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any file, folder or colour text is either read or refused without a failure escaping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFileFolderOrColor_IsReadOrRefused()
    {
        var folder = Directory.CreateTempSubdirectory("kde-fuzz");
        try
        {
            var checkedCases = 0;
            var colors = Gen.OneOf(Gen.Char["# ,0123456789aAfFxg"].Array[0, MostColor], Gen.Const(Array.Empty<char>()));
            var folders = Gen.OneOf(Gen.Const((string?)null), Gen.Const(string.Empty), Gen.Char["abc"].Array[1, MostColor].Select(static letters => new string(letters)));
            Gen.Select(Gen.Enum<FileState>(), Gen.Byte.Array[0, MostBytes], colors, folders, folders).Sample(
                (state, content, color, config, home) =>
                {
                    var index = Interlocked.Increment(ref checkedCases);
                    var read = ReadsAs(Path.Combine(folder.FullName, index.ToString(CultureInfo.InvariantCulture)), state, content);
                    var path = state == FileState.Unnamed && home is null ? KdeColorScheme.UserGlobalsPath() : KdeColorScheme.UserGlobalsPath(config, home);
                    var parsed = KdeColorScheme.TryParseColor(Encoding.UTF8.GetBytes(color), out var argb);
                    var expectedEmpty = !(state == FileState.Unnamed && home is null) && string.IsNullOrEmpty(config) && string.IsNullOrEmpty(home);
                    return read && (path.Length == 0 || !expectedEmpty) && (parsed || argb == 0);
                },
                iter: FuzzCounts.Iterations);

            await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    /// <summary>Puts a file into a state and checks it reads as that state allows.</summary>
    /// <param name="path">The file.</param>
    /// <param name="state">The state.</param>
    /// <param name="content">What it holds.</param>
    /// <returns><see langword="true"/> when it read as it should.</returns>
    private static bool ReadsAs(string path, FileState state, byte[] content)
    {
        if (state == FileState.Unnamed)
        {
            return !KdeColorScheme.TryReadFile(string.Empty, out _);
        }

        if (state == FileState.Missing)
        {
            return !KdeColorScheme.TryReadFile(path, out _);
        }

        File.WriteAllBytes(path, content);
        if (state == FileState.Locked)
        {
            using var held = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return !KdeColorScheme.TryReadFile(path, out _);
        }

        if (state == FileState.Forbidden && !OperatingSystem.IsWindows() && !Environment.IsPrivilegedProcess)
        {
            File.SetUnixFileMode(path, UnixFileMode.None);
            return !KdeColorScheme.TryReadFile(path, out _);
        }

        return KdeColorScheme.TryReadFile(path, out var palette) && palette == KdeColorScheme.Read(content);
    }

    /// <summary>Writes a scheme file: the general group, then each entry in its set's group, with noise between them.</summary>
    /// <param name="entries">The colours.</param>
    /// <param name="noise">The lines that give no colour.</param>
    /// <param name="name">The scheme's name, or <see langword="null"/> for none.</param>
    /// <param name="newLine">The line ending.</param>
    /// <returns>The file's text.</returns>
    private static string Write((int Set, int Role, uint Color, ColorFormat Format, bool Spaced)[] entries, string[] noise, string? name, string newLine)
    {
        var text = new StringBuilder();
        if (name is not null)
        {
            _ = text.Append("[General]").Append(newLine).Append("Name=").Append(name).Append(newLine);
        }

        for (var index = 0; index < entries.Length; index++)
        {
            var (set, role, color, format, spaced) = entries[index];
            var equals = spaced ? " = " : "=";
            _ = text.Append("[Colors:").Append(Sets[set]).Append(']').Append(newLine);
            _ = text.Append(Roles[role]).Append(equals).Append(Format(color, format)).Append(newLine);
            if (index < noise.Length && !noise[index].StartsWith('['))
            {
                _ = text.Append(noise[index]).Append(newLine);
            }
        }

        foreach (var line in noise)
        {
            _ = text.Append(line).Append(newLine);
        }

        return text.ToString();
    }

    /// <summary>Writes a colour.</summary>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="format">How to write it; an opaque-only format falls back to its alpha form for a translucent colour.</param>
    /// <returns>The value.</returns>
    private static string Format(uint argb, ColorFormat format)
    {
        var opaque = argb >> 24 == 0xFF;
        var (alpha, red, green, blue) = (argb >> 24, (argb >> 16) & 0xFF, (argb >> 8) & 0xFF, argb & 0xFF);
        return format switch
        {
            ColorFormat.Channels when opaque => string.Create(CultureInfo.InvariantCulture, $"{red},{green},{blue}"),
            ColorFormat.Hex when opaque => string.Create(CultureInfo.InvariantCulture, $"#{argb & 0xFFFFFF:x6}"),
            ColorFormat.Hex or ColorFormat.HexWithAlpha => string.Create(CultureInfo.InvariantCulture, $"#{argb:X8}"),
            _ => string.Create(CultureInfo.InvariantCulture, $"{red}, {green} ,{blue},{alpha}"),
        };
    }

    /// <summary>Works out the palette a scheme gives: its last value for each colour, over the Breeze palette of its lightness.</summary>
    /// <param name="entries">The colours, in file order.</param>
    /// <param name="name">The scheme's name.</param>
    /// <returns>The palette.</returns>
    private static ControlPalette Expected((int Set, int Role, uint Color, ColorFormat Format, bool Spaced)[] entries, string? name)
    {
        var given = new uint?[Sets.Length * Roles.Length];
        foreach (var (set, role, color, _, _) in entries)
        {
            given[(set * Roles.Length) + role] = color;
        }

        var dark = given[0] is { } window && ColorMath.Luminance(window) < DarkLuminance;
        var fallback = BreezePalettes.For(dark);
        ColorSet[] fallbacks = [fallback.Window, fallback.Button, fallback.View, fallback.Selection, fallback.Tooltip, fallback.Header, fallback.Complementary];
        var sets = new ColorSet[Sets.Length];
        for (var set = 0; set < Sets.Length; set++)
        {
            var defaults = fallbacks[set];
            uint[] standard =
            [
                defaults.Background, defaults.AlternateBackground, defaults.Foreground, defaults.InactiveForeground, defaults.ActiveForeground,
                defaults.LinkForeground, defaults.NegativeForeground, defaults.NeutralForeground, defaults.PositiveForeground,
                defaults.FocusDecoration, defaults.HoverDecoration,
            ];
            var colors = new uint[Roles.Length];
            for (var role = 0; role < Roles.Length; role++)
            {
                colors[role] = given[(set * Roles.Length) + role] ?? standard[role];
            }

            sets[set] = new(colors[0], colors[1], colors[2], colors[3], colors[4], colors[5], colors[6], colors[7], colors[8], colors[9], colors[10]);
        }

        var trimmed = name?.Trim();
        return new(string.IsNullOrEmpty(trimmed) ? fallback.Name : trimmed, dark, sets[0], sets[1], sets[2], sets[3], sets[4], sets[5], sets[6]);
    }
}
