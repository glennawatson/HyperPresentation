// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Images;

namespace HyperPresentation.Icons.Tests;

/// <summary>The layouts and pictures the tests bake.</summary>
internal static class IconSamples
{
    /// <summary>The class of the sample screen, with its namespace.</summary>
    internal const string Screen = "Sample.HubView";

    /// <summary>The name of the sample icon.</summary>
    internal const string Mark = "mark";

    /// <summary>The file of the sample icon.</summary>
    internal const string MarkFile = "mark.svg";

    /// <summary>The fill of the sample icon.</summary>
    internal const string Red = "#ff0000";

    /// <summary>The name of the Linux end point.</summary>
    internal const string Linux = "Linux";

    /// <summary>The sides the sample pictures are baked at, so tests stay fast.</summary>
    internal const string Sizes = "[16, 24]";

    /// <summary>The C# of the sample screen's class: the part the layout generator writes, and a way to reach what the end point generator gives it.</summary>
    internal const string ScreenSource = """
        namespace Sample;

        public sealed partial class HubView
        {
            private static partial global::HyperPresentation.Controls.Icons.BakedScreen BakedIcons();

            public static global::HyperPresentation.Controls.Icons.BakedScreen Screen() => BakedIcons();
        }
        """;

    /// <summary>The side of an SVG picture in its own units.</summary>
    private const int PictureUnits = 24;

    /// <summary>The space around the sample square in its 24 unit picture.</summary>
    private const int MarginOfSquare = 4;

    /// <summary>The side of a picture the tests make.</summary>
    private const int PictureSide = 8;

    /// <summary>The bytes in one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The place of the red byte in a BGRA pixel.</summary>
    private const int RedAt = 2;

    /// <summary>The place of the alpha byte in a BGRA pixel.</summary>
    private const int AlphaAt = 3;

    /// <summary>Makes an SVG of a square.</summary>
    /// <param name="fill">The square's fill, as an SVG colour.</param>
    /// <returns>The document.</returns>
    internal static string Svg(string fill) => Svg(fill, MarginOfSquare);

    /// <summary>Makes an SVG of a square with a margin around it.</summary>
    /// <param name="fill">The square's fill, as an SVG colour.</param>
    /// <param name="margin">The space around the square, in a 24 unit picture.</param>
    /// <returns>The document.</returns>
    internal static string Svg(string fill, int margin)
    {
        var side = PictureUnits - (margin + margin);
        return $"""<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24"><rect x="{margin}" y="{margin}" width="{side}" height="{side}" fill="{fill}"/></svg>""";
    }

    /// <summary>Makes the settings of a project that sets the opt out of baking.</summary>
    /// <param name="setting">The value of the opt out.</param>
    /// <returns>The settings, by their build property names.</returns>
    internal static Dictionary<string, string> OptOut(string setting) => new() { ["build_property.HyperPresentationBakeIcons"] = setting };

    /// <summary>Makes a layout with one screen that declares icons and shows them.</summary>
    /// <param name="screen">The screen's class.</param>
    /// <param name="icons">The members of the <c>icons</c> object.</param>
    /// <param name="used">The names of the icons the controls show.</param>
    /// <returns>The layout.</returns>
    internal static string Layout(string screen, string icons, params string[] used)
    {
        var children = string.Join(", ", used.Select(static name => $$"""{ "type": "ToolButton", "iconName": "{{name}}" }"""));
        return $$"""{ "class": "{{screen}}", "icons": { {{icons}} }, "root": { "type": "Column", "children": [ {{children}} ] } }""";
    }

    /// <summary>Makes a layout whose one icon is a file, shown by a control.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="file">The file's name.</param>
    /// <param name="members">More members of the declaration, written after the file, such as <c>, "tint": true</c>.</param>
    /// <returns>The layout.</returns>
    internal static string Hub(string name, string file, string members) => Hub(Screen, name, file, members);

    /// <summary>Makes a layout of a class whose one icon is a file, shown by a control.</summary>
    /// <param name="screen">The screen's class.</param>
    /// <param name="name">The icon's name.</param>
    /// <param name="file">The file's name.</param>
    /// <param name="members">More members of the declaration, written after the file.</param>
    /// <returns>The layout.</returns>
    internal static string Hub(string screen, string name, string file, string members) =>
        Layout(
            screen,
            $$"""
            "{{name}}": { "file": "{{file}}", "sizes": {{Sizes}}{{members}} }
            """,
            name);

    /// <summary>Makes a PNG of a red square.</summary>
    /// <returns>The file's bytes.</returns>
    internal static async Task<byte[]> PngAsync()
    {
        var pixels = new byte[PictureSide * PictureSide * PixelBytes];
        for (var i = 0; i < pixels.Length; i += PixelBytes)
        {
            pixels[i + RedAt] = byte.MaxValue;
            pixels[i + AlphaAt] = byte.MaxValue;
        }

        var image = RedGreenBlueAlphaImage.CopyFromPremultipliedBlueGreenRedAlpha(new(PictureSide, PictureSide), pixels, PictureSide * PixelBytes, CancellationToken.None);
        var path = Path.Combine(Path.GetTempPath(), $"hpicons-{Guid.NewGuid():N}.png");
        try
        {
            await ImageFiles.SaveAsync(path, image, CancellationToken.None);
            return await File.ReadAllBytesAsync(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
