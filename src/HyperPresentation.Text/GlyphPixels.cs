// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Text;

/// <summary>Writes glyph outlines into the premultiplied pixels of a surface.</summary>
internal static class GlyphPixels
{
    /// <summary>Replaces the target's pixels with the outlines filled in their colour over a clear background.</summary>
    /// <param name="target">The surface pixels.</param>
    /// <param name="ink">The outlines and their colour.</param>
    /// <returns>Always <see langword="true"/>, since every pixel is written.</returns>
    internal static bool Write(RenderTarget target, in GlyphInk ink)
    {
        RenderTargetShapes.Clear(target);

        // Fonts wind their outlines so that overlapping strokes add up, which is the non-zero rule.
        RenderTargetShapes.Fill(target, ink.Outlines, ink.Color, ImageFillRule.NonZero);
        return true;
    }
}
