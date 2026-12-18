// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Reads pointer pictures from the desktop's cursor theme, for a compositor that cannot be asked for a pointer by shape. The files
/// are in the Xcursor format, read here so that no cursor library is needed.
/// </summary>
[DebuggerDisplay("XcursorTheme: {_name}, {_size} pixels")]
internal sealed class XcursorTheme
{
    /// <summary>The pointer size when the desktop names none.</summary>
    private const int DefaultSize = 24;

    /// <summary>The widest and tallest picture taken.</summary>
    private const int LargestSide = 512;

    /// <summary>The largest cursor file read.</summary>
    private const int LargestFile = 8 * 1024 * 1024;

    /// <summary>The most themes followed from one that inherits another.</summary>
    private const int MostThemes = 8;

    /// <summary>The bytes of the file's header.</summary>
    private const int FileHeader = 16;

    /// <summary>The bytes of one table of contents entry.</summary>
    private const int ContentsEntry = 12;

    /// <summary>The most table of contents entries read.</summary>
    private const int MostEntries = 1024;

    /// <summary>The bytes of an image chunk's header.</summary>
    private const int ImageHeader = 36;

    /// <summary>Where the number of contents entries is in the header.</summary>
    private const int CountOffset = 12;

    /// <summary>Where a contents entry gives the image's size.</summary>
    private const int SizeOffset = 4;

    /// <summary>Where a contents entry gives the chunk's place.</summary>
    private const int PositionOffset = 8;

    /// <summary>Where an image chunk gives its width.</summary>
    private const int WidthOffset = 16;

    /// <summary>Where an image chunk gives its height.</summary>
    private const int HeightOffset = 20;

    /// <summary>Where an image chunk gives the hot spot across.</summary>
    private const int HotXOffset = 24;

    /// <summary>Where an image chunk gives the hot spot down.</summary>
    private const int HotYOffset = 28;

    /// <summary>The type of an image chunk.</summary>
    private const uint ImageType = 0xFFFD0002;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The file a theme names the themes it takes the rest from in.</summary>
    private const string Index = "index.theme";

    /// <summary>The line of the index that names them.</summary>
    private const string Inherits = "Inherits";

    /// <summary>The names each cursor goes by, the newer first, in the order of <see cref="PointerCursor"/>.</summary>
    private static readonly string[][] Names =
    [
        ["default", "left_ptr"],
        ["default", "left_ptr"],
        ["pointer", "hand2", "hand1"],
        ["crosshair", "cross"],
        ["text", "xterm"],
        ["move", "fleur"],
        ["ew-resize", "sb_h_double_arrow"],
        ["ns-resize", "sb_v_double_arrow"],
    ];

    /// <summary>The folders themes are looked for in.</summary>
    private readonly string[] _roots;

    /// <summary>The theme's name.</summary>
    private readonly string _name;

    /// <summary>The pointer size in the compositor's units.</summary>
    private readonly int _size;

    /// <summary>Initializes a new instance of the <see cref="XcursorTheme"/> class.</summary>
    /// <param name="roots">The folders themes are looked for in.</param>
    /// <param name="name">The theme's name.</param>
    /// <param name="size">The pointer size.</param>
    internal XcursorTheme(string[] roots, string name, int size)
    {
        _roots = roots;
        _name = name;
        _size = size is > 0 and <= LargestSide ? size : DefaultSize;
    }

    /// <summary>Makes the theme the desktop's variables name.</summary>
    /// <returns>The theme.</returns>
    internal static XcursorTheme FromEnvironment()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var paths = Environment.GetEnvironmentVariable("XCURSOR_PATH") is { Length: > 0 } path
            ? path.Split(':', StringSplitOptions.RemoveEmptyEntries)
            : [Path.Combine(home, ".local/share/icons"), Path.Combine(home, ".icons"), "/usr/share/icons", "/usr/share/pixmaps"];
        var name = Environment.GetEnvironmentVariable("XCURSOR_THEME") is { Length: > 0 } theme ? theme : "default";
        _ = int.TryParse(Environment.GetEnvironmentVariable("XCURSOR_SIZE"), out var size);
        return new(paths, name, size);
    }

    /// <summary>Reads the image nearest to a size from the bytes of an Xcursor file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="wanted">The size wanted.</param>
    /// <returns>The image, or <see langword="null"/> when the file holds none that can be used.</returns>
    internal static XcursorImage? Parse(ReadOnlySpan<byte> file, int wanted)
    {
        if (file.Length < FileHeader || !file.StartsWith("Xcur"u8))
        {
            return null;
        }

        var best = -1;
        var bestDistance = long.MaxValue;
        var count = Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(file[CountOffset..]), MostEntries);
        for (var entry = 0; entry < count && FileHeader + ((entry + 1) * ContentsEntry) <= file.Length; entry++)
        {
            var contents = file[(FileHeader + (entry * ContentsEntry))..];
            var distance = Math.Abs((long)BinaryPrimitives.ReadUInt32LittleEndian(contents[SizeOffset..]) - wanted);
            var position = BinaryPrimitives.ReadUInt32LittleEndian(contents[PositionOffset..]);
            if (BinaryPrimitives.ReadUInt32LittleEndian(contents) != ImageType || distance >= bestDistance || position > file.Length - ImageHeader)
            {
                continue;
            }

            best = (int)position;
            bestDistance = distance;
        }

        return best < 0 ? null : ReadImage(file[best..]);
    }

    /// <summary>Reads the picture of a cursor nearest to the size wanted.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <param name="scale">Device pixels for each of the compositor's units, a whole number.</param>
    /// <returns>The picture, or <see langword="null"/> when no theme has one.</returns>
    internal XcursorImage? Load(PointerCursor cursor, int scale)
    {
        var names = Names[(uint)cursor < (uint)Names.Length ? (int)cursor : 0];
        var themes = new List<string> { _name };
        for (var at = 0; at < themes.Count; at++)
        {
            foreach (var root in _roots)
            {
                var folder = Path.Combine(root, themes[at]);
                if (LoadFrom(folder, names, _size * scale) is { } image)
                {
                    return image;
                }

                FollowInherited(folder, themes);
            }

            // Every theme ends at the default one, which most systems point at the desktop's choice.
            AddTheme(themes, "default");
        }

        return null;
    }

    /// <summary>Reads one image chunk.</summary>
    /// <param name="chunk">The chunk and what follows it.</param>
    /// <returns>The image, or <see langword="null"/> when its size cannot be drawn or its pixels are cut short.</returns>
    private static XcursorImage? ReadImage(ReadOnlySpan<byte> chunk)
    {
        var width = BinaryPrimitives.ReadUInt32LittleEndian(chunk[WidthOffset..]);
        var height = BinaryPrimitives.ReadUInt32LittleEndian(chunk[HeightOffset..]);
        if (width is 0 or > LargestSide || height is 0 or > LargestSide || chunk.Length - ImageHeader < width * height * BytesPerPixel)
        {
            return null;
        }

        var hotX = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(chunk[HotXOffset..]), width - 1);
        var hotY = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(chunk[HotYOffset..]), height - 1);
        return new((int)width, (int)height, hotX, hotY, chunk.Slice(ImageHeader, (int)(width * height * BytesPerPixel)).ToArray());
    }

    /// <summary>Reads the first of a cursor's names a theme folder has.</summary>
    /// <param name="folder">The theme folder.</param>
    /// <param name="names">The names.</param>
    /// <param name="wanted">The size wanted.</param>
    /// <returns>The image, or <see langword="null"/>.</returns>
    private static XcursorImage? LoadFrom(string folder, string[] names, int wanted)
    {
        foreach (var name in names)
        {
            var file = new FileInfo(Path.Combine(folder, "cursors", name));
            if (ReadLimited(file) is { } bytes && Parse(bytes, wanted) is { } image)
            {
                return image;
            }
        }

        return null;
    }

    /// <summary>Reads a file of a sensible size.</summary>
    /// <param name="file">The file.</param>
    /// <returns>Its bytes, or <see langword="null"/> when it is missing, too large or cannot be read.</returns>
    private static byte[]? ReadLimited(FileInfo file)
    {
        try
        {
            // Most cursor names are links, and a link's own length is not its target's.
            var target = file.ResolveLinkTarget(true) as FileInfo ?? file;
            return target.Exists && target.Length <= LargestFile ? File.ReadAllBytes(target.FullName) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Adds the themes a theme takes its missing cursors from.</summary>
    /// <param name="folder">The theme folder.</param>
    /// <param name="themes">The themes to look in.</param>
    private static void FollowInherited(string folder, List<string> themes)
    {
        if (ReadLimited(new(Path.Combine(folder, Index))) is not { } bytes)
        {
            return;
        }

        foreach (var line in System.Text.Encoding.UTF8.GetString(bytes).Split('\n'))
        {
            var equals = line.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0 || !line.AsSpan(0, equals).Trim().SequenceEqual(Inherits))
            {
                continue;
            }

            foreach (var parent in line[(equals + 1)..].Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                AddTheme(themes, parent);
            }
        }
    }

    /// <summary>Adds a theme not looked in yet, up to the most followed.</summary>
    /// <param name="themes">The themes to look in.</param>
    /// <param name="theme">The theme.</param>
    private static void AddTheme(List<string> themes, string theme)
    {
        if (themes.Count < MostThemes && !themes.Contains(theme))
        {
            themes.Add(theme);
        }
    }
}
