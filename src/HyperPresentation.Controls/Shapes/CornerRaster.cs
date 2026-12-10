// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>Draws the tile of one rounded corner: a quarter circle of fill inside a ring of border.</summary>
internal static class CornerRaster
{
    /// <summary>Writes the corner.</summary>
    /// <param name="target">The tile, <see cref="CornerKey.Radius"/> pixels square.</param>
    /// <param name="key">The corner.</param>
    /// <returns><see langword="true"/>, as the tile always holds the corner.</returns>
    internal static bool Write(RenderTarget target, in CornerKey key)
    {
        RenderTargetShapes.Clear(target);
        var radius = (float)key.Radius;
        var inner = radius - Math.Max(0, key.Line);

        // The circle's centre is the tile corner that faces into the box.
        var centre = CentreOf(key.Corner, radius);
        var path = new ImagePath();
        if (inner > 0)
        {
            _ = path.AddEllipse(centre, new(inner, inner));
            RenderTargetShapes.Fill(target, path, key.Fill, ImageFillRule.NonZero);
            path.Clear();
        }

        if (key.Line > 0)
        {
            // The border is the ring between the two circles, which the even-odd rule leaves when one circle sits inside the other.
            _ = path.AddEllipse(centre, new(radius, radius));
            if (inner > 0)
            {
                _ = path.AddEllipse(centre, new(inner, inner));
            }

            RenderTargetShapes.Fill(target, path, key.Border, ImageFillRule.EvenOdd);
        }

        return true;
    }

    /// <summary>Gets the centre of a corner's circle in its tile.</summary>
    /// <param name="corner">The corner.</param>
    /// <param name="radius">The radius, which is the tile's side.</param>
    /// <returns>The centre.</returns>
    internal static Vector2 CentreOf(Corner corner, float radius) =>
        new(corner is Corner.TopRight or Corner.BottomRight ? 0 : radius, corner is Corner.BottomLeft or Corner.BottomRight ? 0 : radius);
}
