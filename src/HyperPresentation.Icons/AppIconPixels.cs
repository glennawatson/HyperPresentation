// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons;

/// <summary>Works with the pixels of an app icon.</summary>
internal static class AppIconPixels
{
    /// <summary>The offset of the green byte in a pixel.</summary>
    private const int GreenAt = 1;

    /// <summary>The offset of the third colour byte in a pixel.</summary>
    private const int ThirdAt = 2;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaAt = 3;

    /// <summary>Turns a premultiplied BGRA pixel into a straight-alpha RGBA pixel.</summary>
    /// <param name="pixel">The four bytes.</param>
    internal static void Straighten(Span<byte> pixel)
    {
        int alpha = pixel[AlphaAt];
        var blue = pixel[0];
        var red = pixel[ThirdAt];
        pixel[0] = Divide(red, alpha);
        pixel[GreenAt] = Divide(pixel[GreenAt], alpha);
        pixel[ThirdAt] = Divide(blue, alpha);
    }

    /// <summary>Takes the alpha back out of a premultiplied colour byte.</summary>
    /// <param name="value">The colour byte.</param>
    /// <param name="alpha">The pixel's alpha.</param>
    /// <returns>The straight colour byte.</returns>
    private static byte Divide(byte value, int alpha) =>
        alpha == 0 ? (byte)0 : (byte)Math.Min(byte.MaxValue, ((value * byte.MaxValue) + (alpha >> 1)) / alpha);
}
