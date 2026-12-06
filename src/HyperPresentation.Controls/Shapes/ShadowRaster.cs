// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// Draws one piece of the soft shadow under a menu or tool tip: dark where it meets the box and fading to nothing at its reach,
/// on a curve close to a blur without the cost of one.
/// </summary>
internal static class ShadowRaster
{
    /// <summary>Gets the size of the tile a piece needs.</summary>
    /// <param name="key">The piece.</param>
    /// <returns>The width and height in pixels.</returns>
    internal static TileSize SizeOf(in ShadowKey key)
    {
        var corner = key.Reach + key.Radius;
        return key.Part switch
        {
            ShadowPart.Top or ShadowPart.Bottom => new(1, key.Reach),
            ShadowPart.Left or ShadowPart.Right => new(key.Reach, 1),
            _ => new(corner, corner),
        };
    }

    /// <summary>Writes the piece.</summary>
    /// <param name="target">The tile.</param>
    /// <param name="key">The piece.</param>
    /// <returns><see langword="true"/>, as the tile always holds the piece.</returns>
    internal static bool Write(RenderTarget target, in ShadowKey key)
    {
        for (var y = 0; y < target.Height; y++)
        {
            var row = target.Pixels.Slice(y * target.Stride, target.Width * Ink.PixelBytes);
            for (var x = 0; x < target.Width; x++)
            {
                var outside = DistanceOutside(in key, x + Ink.Half, y + Ink.Half);
                Ink.Put(row.Slice(x * Ink.PixelBytes, Ink.PixelBytes), key.Color, Falloff(outside, key.Reach));
            }
        }

        return true;
    }

    /// <summary>Gets how far a point of the tile lies outside the box.</summary>
    /// <param name="key">The piece.</param>
    /// <param name="x">The point's x in the tile.</param>
    /// <param name="y">The point's y in the tile.</param>
    /// <returns>The distance, 0 inside the box.</returns>
    private static double DistanceOutside(in ShadowKey key, double x, double y)
    {
        var reach = (double)key.Reach;
        var corner = reach + key.Radius;
        return key.Part switch
        {
            ShadowPart.Top => reach - y,
            ShadowPart.Bottom => y,
            ShadowPart.Left => reach - x,
            ShadowPart.Right => x,
            ShadowPart.TopLeft => Round(corner - x, corner - y, key.Radius),
            ShadowPart.TopRight => Round(x, corner - y, key.Radius),
            ShadowPart.BottomLeft => Round(corner - x, y, key.Radius),
            _ => Round(x, y, key.Radius),
        };
    }

    /// <summary>Gets how far a point lies outside a rounded corner, measured from the corner's centre.</summary>
    /// <param name="dx">The point's distance across from the centre.</param>
    /// <param name="dy">The point's distance down from the centre.</param>
    /// <param name="radius">The corner's radius.</param>
    /// <returns>The distance, 0 inside.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Round(double dx, double dy, int radius) => Math.Max(0, Math.Sqrt((dx * dx) + (dy * dy)) - radius);

    /// <summary>Gets the strength of the shadow at a distance from the box.</summary>
    /// <param name="distance">The distance.</param>
    /// <param name="reach">The reach.</param>
    /// <returns>The strength, from 0 to 1.</returns>
    private static double Falloff(double distance, int reach)
    {
        var left = 1 - Math.Clamp(distance / Math.Max(1, reach), 0, 1);
        return left * left;
    }
}
