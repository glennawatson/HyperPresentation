// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>Draws one corner of a rounded box, outline and inside, anti-aliased, into a tile as wide and tall as the radius.</summary>
internal static class CornerRaster
{
    /// <summary>Writes the corner.</summary>
    /// <param name="target">The tile, <see cref="CornerKey.Radius"/> pixels square.</param>
    /// <param name="key">The corner.</param>
    /// <returns><see langword="true"/>, as the tile always holds the corner.</returns>
    internal static bool Write(RenderTarget target, in CornerKey key)
    {
        var radius = (double)key.Radius;
        var inner = radius - Math.Max(0, key.Line);
        var right = key.Corner is Corner.TopRight or Corner.BottomRight;
        var bottom = key.Corner is Corner.BottomLeft or Corner.BottomRight;
        for (var y = 0; y < target.Height; y++)
        {
            var row = target.Pixels.Slice(y * target.Stride, target.Width * Ink.PixelBytes);
            var dy = bottom ? y + Ink.Half : radius - (y + Ink.Half);
            for (var x = 0; x < target.Width; x++)
            {
                var dx = right ? x + Ink.Half : radius - (x + Ink.Half);
                var distance = Math.Sqrt((dx * dx) + (dy * dy));
                var outer = Ink.Coverage(radius - distance);
                var fill = inner > 0 ? Ink.Coverage(inner - distance) : 0;
                Ink.Put(row.Slice(x * Ink.PixelBytes, Ink.PixelBytes), key.Fill, fill, key.Border, outer - fill);
            }
        }

        return true;
    }
}
