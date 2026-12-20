// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;

namespace HyperPresentation.Windowing.Rendering;

/// <summary>Fades the colours of what is drawn.</summary>
internal static class QuadFading
{
    /// <summary>The bits to move alpha up to its place in a colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bits of a colour that hold red, green and blue.</summary>
    private const uint ColorMask = 0x00FFFFFF;

    /// <summary>Lowers the alpha of a colour by an opacity.</summary>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="opacity">The opacity out of 255.</param>
    /// <returns>The colour with its alpha scaled.</returns>
    internal static uint Faded(uint argb, uint opacity)
    {
        var alpha = (uint)PremultipliedColor.DivideBy255((int)((argb >> AlphaShift) * opacity));
        return (argb & ColorMask) | (alpha << AlphaShift);
    }
}
