// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Images;
using HyperPresentation.Icons;

namespace HyperPresentation.Testing;

/// <summary>The source pictures that give each kind of baked icon: a mask from an SVG, and a colour picture from an SVG and from a PNG.</summary>
internal static class BakedIconSources
{
    /// <summary>The side of the PNG source, which is not one of the baked sizes, so it is resampled.</summary>
    private const int PictureSide = 37;

    /// <summary>The bytes in one pixel.</summary>
    private const int PixelBytes = sizeof(uint);

    /// <summary>Gets an SVG drawn in <c>currentColor</c>, which bakes to a mask with soft edges.</summary>
    internal static ReadOnlyMemory<byte> MaskSvg { get; } = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16">
          <circle cx="8" cy="8" r="6.3" fill="currentColor"/>
          <rect x="1" y="1" width="5" height="3" fill="currentColor" fill-opacity="0.4"/>
        </svg>
        """u8.ToArray();

    /// <summary>Gets an SVG with its own colours and opacity, which bakes to a picture when it is not tinted.</summary>
    internal static ReadOnlyMemory<byte> ColourSvg { get; } = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16">
          <circle cx="8" cy="8" r="6.3" fill="#d02060"/>
          <rect x="1" y="1" width="9" height="5" fill="#1080f0" fill-opacity="0.5"/>
        </svg>
        """u8.ToArray();

    /// <summary>Makes a PNG whose colours and opacity differ from pixel to pixel.</summary>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>The file's bytes.</returns>
    internal static async Task<byte[]> PngAsync(CancellationToken cancellationToken)
    {
        var pixels = new byte[PictureSide * PictureSide * PixelBytes];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = unchecked((byte)(i * PictureSide / PixelBytes));
        }

        // The colours of premultiplied pixels are never above their opacity.
        for (var i = 0; i < pixels.Length; i += PixelBytes)
        {
            var alpha = pixels.AsSpan(i, PixelBytes)[^1];
            foreach (ref var channel in pixels.AsSpan(i, PixelBytes - 1))
            {
                channel = Math.Min(channel, alpha);
            }
        }

        var image = RedGreenBlueAlphaImage.CopyFromPremultipliedBlueGreenRedAlpha(new(PictureSide, PictureSide), pixels, PictureSide * PixelBytes, cancellationToken);
        var path = Path.Combine(Path.GetTempPath(), $"hyperpresentation-icon-{Guid.NewGuid():N}.png");
        try
        {
            await ImageFiles.SaveAsync(path, image, cancellationToken).ConfigureAwait(false);
            return await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Makes the declaration of an icon that bakes at the usual sizes.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="mask">Whether the icon is a mask.</param>
    /// <returns>The declaration.</returns>
    internal static IconDeclaration Declaration(string name, bool mask) => new(name, name, string.Empty, mask ? "true" : "false", string.Empty, 0, 0);
}
