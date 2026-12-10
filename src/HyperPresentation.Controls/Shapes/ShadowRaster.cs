// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Images;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// Draws one piece of the soft shadow under a menu or tool tip. A whole rounded box is filled and blurred, and the piece is cut
/// from it: a corner, or one pixel wide slice of an edge that is stretched along the side.
/// </summary>
internal static class ShadowRaster
{
    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The sides of a box: a reach or a radius on each.</summary>
    private const int Sides = 2;

    /// <summary>How many standard deviations of the blur fit in the reach, where its weight has all but faded.</summary>
    private const float ReachDeviations = 3F;

    /// <summary>Gets the size of the tile a piece needs.</summary>
    /// <param name="key">The piece.</param>
    /// <returns>The tile size.</returns>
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
    /// <param name="target">The tile, <see cref="SizeOf"/> in size.</param>
    /// <param name="key">The piece.</param>
    /// <returns><see langword="true"/>, as the tile always holds the piece.</returns>
    internal static bool Write(RenderTarget target, in ShadowKey key)
    {
        // A reach or radius below zero is drawn as none, and the square is never smaller than the tile cut from it.
        var piece = key with { Reach = Math.Max(0, key.Reach), Radius = Math.Max(0, key.Radius) };
        var side = Math.Max(SideOf(in piece), Math.Max(target.Width, target.Height));
        using var shadow = ImageFrame.Create(new(side, side));
        var box = BoxSideOf(in piece);
        var outline = new ImagePath().AddRoundedRectangle(new(piece.Reach, piece.Reach), new(box, box), piece.Radius);

        // The frame is HyperCodecs' own, but its pixels are only copied into the BGRA tile, so it is painted in BGRA order too.
        var color = PremultipliedColor.ToBgraImageColor(piece.Color);

        // A whole box is drawn and blurred, so every piece cut from it meets its neighbours. Nothing cancels a tile half made.
        ImageShapes.Fill(shadow, outline, color, ImageFillRule.NonZero, CancellationToken.None);
        if (piece.Reach > 0)
        {
            ImageBlur.Gaussian(shadow, Math.Min(piece.Reach / ReachDeviations, ImageBlur.MaximumDeviation), CancellationToken.None);
        }

        var area = AreaOf(piece.Part, new(target.Width, target.Height), side);
        var stride = shadow.Layout.Stride;
        for (var y = 0; y < area.Height; y++)
        {
            shadow.Pixels.Slice(((area.Y + y) * stride) + (area.X * BytesPerPixel), area.Width * BytesPerPixel)
                .CopyTo(target.Pixels.Slice(y * target.Stride, area.Width * BytesPerPixel));
        }

        return true;
    }

    /// <summary>Gets the side of the box that is blurred, wide enough that a straight run of edge lies between its corners.</summary>
    /// <param name="key">The piece.</param>
    /// <returns>The side in pixels.</returns>
    internal static int BoxSideOf(in ShadowKey key) => Sides * (key.Reach + key.Radius);

    /// <summary>Gets the side of the square holding the blurred box and its reach on every side.</summary>
    /// <param name="key">The piece.</param>
    /// <returns>The side in pixels.</returns>
    internal static int SideOf(in ShadowKey key) => BoxSideOf(in key) + (Sides * key.Reach);

    /// <summary>Gets where a piece lies in the square holding the blurred box.</summary>
    /// <param name="part">The piece.</param>
    /// <param name="size">The piece's tile size, no larger than the square.</param>
    /// <param name="side">The side of the square.</param>
    /// <returns>The piece's area.</returns>
    internal static ImageRectangle AreaOf(ShadowPart part, TileSize size, int side)
    {
        var far = side - size.Width;
        var low = side - size.Height;
        var middle = side / Sides;
        return part switch
        {
            ShadowPart.TopLeft => new(0, 0, size.Width, size.Height),
            ShadowPart.TopRight => new(far, 0, size.Width, size.Height),
            ShadowPart.BottomLeft => new(0, low, size.Width, size.Height),
            ShadowPart.Top => new(middle, 0, size.Width, size.Height),
            ShadowPart.Bottom => new(middle, low, size.Width, size.Height),
            ShadowPart.Left => new(0, middle, size.Width, size.Height),
            ShadowPart.Right => new(far, middle, size.Width, size.Height),
            _ => new(far, low, size.Width, size.Height),
        };
    }
}
