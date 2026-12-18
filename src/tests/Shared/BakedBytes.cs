// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Testing;

/// <summary>Makes baked icons, and screens of them, for tests straight from the format's description, so what the loader reads is checked against the format and not against the baker.</summary>
internal static class BakedBytes
{
    /// <summary>Makes a baked mask.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <param name="opacity">Gives the opacity of the pixel at a size, a column and a row.</param>
    /// <returns>The baked bytes.</returns>
    internal static byte[] Mask(BakeTarget target, int[] sizes, Func<int, int, int, byte> opacity) => BakedIconBytes.Mask(target, sizes, opacity);

    /// <summary>Makes a baked picture.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <param name="pixel">Gives the premultiplied pixel at a size, a column and a row as 0xAARRGGBB.</param>
    /// <returns>The baked bytes.</returns>
    internal static byte[] Bitmap(BakeTarget target, int[] sizes, Func<int, int, int, uint> pixel) => BakedIconBytes.Bitmap(target, sizes, pixel);

    /// <summary>Makes the screen of some baked icons that reads them from memory.</summary>
    /// <param name="screen">The screen's class.</param>
    /// <param name="target">The end point.</param>
    /// <param name="icons">The icons.</param>
    /// <returns>The screen.</returns>
    internal static BakedScreen Screen(string screen, BakeTarget target, params NamedIcon[] icons)
    {
        var names = new string[icons.Length];
        for (var i = 0; i < names.Length; i++)
        {
            names[i] = icons[i].Name;
        }

        return new(screen, target, names, index => icons[index].Bytes);
    }
}
