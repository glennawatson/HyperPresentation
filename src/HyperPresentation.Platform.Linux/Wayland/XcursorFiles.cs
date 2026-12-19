// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Reads cursor themes and the pictures in them.</summary>
internal static class XcursorFiles
{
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

    /// <summary>Reads the first of a cursor's names a theme folder has.</summary>
    /// <param name="folder">The theme folder.</param>
    /// <param name="names">The names.</param>
    /// <param name="wanted">The size wanted.</param>
    /// <returns>The image, or <see langword="null"/>.</returns>
    internal static XcursorImage? LoadFrom(string folder, string[] names, int wanted)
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

    /// <summary>Adds the themes a theme takes its missing cursors from.</summary>
    /// <param name="folder">The theme folder.</param>
    /// <param name="themes">The themes to look in.</param>
    internal static void FollowInherited(string folder, List<string> themes)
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
    internal static void AddTheme(List<string> themes, string theme)
    {
        if (themes.Count < MostThemes && !themes.Contains(theme))
        {
            themes.Add(theme);
        }
    }

    /// <summary>Reads one image chunk.</summary>
    /// <param name="chunk">The chunk and what follows it.</param>
    /// <returns>The image, or <see langword="null"/> when its size cannot be drawn or its pixels are cut short.</returns>
    private static XcursorImage? ReadImage(ReadOnlySpan<byte> chunk)
    {
        var width = BinaryPrimitives.ReadUInt32LittleEndian(chunk[WidthOffset..]);
        var height = BinaryPrimitives.ReadUInt32LittleEndian(chunk[HeightOffset..]);
        if (width is 0 or > XcursorTheme.LargestSide || height is 0 or > XcursorTheme.LargestSide || chunk.Length - ImageHeader < width * height * BytesPerPixel)
        {
            return null;
        }

        var hotX = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(chunk[HotXOffset..]), width - 1);
        var hotY = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(chunk[HotYOffset..]), height - 1);
        return new((int)width, (int)height, hotX, hotY, chunk.Slice(ImageHeader, (int)(width * height * BytesPerPixel)).ToArray());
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
}
