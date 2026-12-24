// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Icons;

/// <summary>
/// Writes the icons a browser asks of a page, laid out as they are served from the web root: <c>favicon.ico</c> for the tab
/// (<see href="https://html.spec.whatwg.org/multipage/links.html#rel-icon"/>), the PNGs a web app manifest names for an installed
/// app (<see href="https://www.w3.org/TR/appmanifest/#icons-member"/>), the picture an Apple device puts on its home screen, and
/// the SVG, when the source is one.
/// </summary>
public static class WebIcons
{
    /// <summary>The name of the icon a browser asks for when a page names none.</summary>
    public static readonly string Favicon = "favicon.ico";

    /// <summary>The name of the picture an Apple device puts on its home screen.</summary>
    public static readonly string AppleTouchIcon = "apple-touch-icon.png";

    /// <summary>The name of the SVG, which is written for an SVG source.</summary>
    public static readonly string Vector = "icon.svg";

    /// <summary>The side of the picture an Apple device asks for.</summary>
    private const int AppleTouchSize = 180;

    /// <summary>The sizes a web app manifest's icons are written in, which never change: one for a launcher and one for a splash screen.</summary>
    private static readonly int[] ManifestSizes = [192, 512];

    /// <summary>Gets the sizes of the icons a web app manifest names.</summary>
    /// <returns>The sizes, smallest first, in an array the caller owns.</returns>
    public static int[] Sizes() => [.. ManifestSizes];

    /// <summary>Gets the name of the manifest's icon of one size.</summary>
    /// <param name="size">The side of the icon in pixels.</param>
    /// <returns>The file's path from the web root, with a forward slash.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string NameOf(int size) => string.Create(CultureInfo.InvariantCulture, $"icons/icon-{size}.png");

    /// <summary>Makes the icon files.</summary>
    /// <param name="art">The art.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The files, with paths relative to the web root.</returns>
    public static IconThemeFile[] Files(AppIconArt art, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(art);
        List<IconThemeFile> files = [new(Favicon, IcoFile.Write(art, cancellationToken)), new(AppleTouchIcon, AppIconArt.Png(art, AppleTouchSize, cancellationToken))];
        foreach (var size in ManifestSizes)
        {
            files.Add(new(NameOf(size), AppIconArt.Png(art, size, cancellationToken)));
        }

        if (art.Picture is null)
        {
            files.Add(new(Vector, art.Document.ToArray()));
        }

        return [.. files];
    }
}
