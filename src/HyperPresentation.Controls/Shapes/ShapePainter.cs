// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Shapes;

/// <summary>
/// Draws rounded boxes, glyphs and shadows into a frame. A box is four cached corner tiles and up to nine solid rectangles that
/// never overlap, so a see-through fill or outline is laid down once everywhere and every backend draws it the same. Boxes are
/// snapped to whole pixels, so outlines stay crisp.
/// </summary>
public static class ShapePainter
{
    /// <summary>The parts of a glyph's side its stroke is as thick as.</summary>
    private const int StrokeParts = 8;

    /// <summary>The share of a shadow's reach it is moved down by, so light seems to fall from above as on the KDE desktop.</summary>
    private const int DropParts = 4;

    /// <summary>
    /// The largest corner radius, and the largest side of a glyph's tile, in device pixels. A tile is a square of pixels kept in the
    /// cache, so a box or glyph sized to an element far bigger than any screen would otherwise make one of gigabytes.
    /// </summary>
    private const int MostTile = 512;

    /// <summary>Draws a rounded box with an outline.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces of the frame's backend.</param>
    /// <param name="bounds">The box's outer edge.</param>
    /// <param name="radius">The corner radius in device pixels.</param>
    /// <param name="fill">The inside colour, or 0 for none.</param>
    /// <param name="border">The outline colour, or 0 for none.</param>
    /// <param name="line">The outline thickness in device pixels.</param>
    public static void Box(IFramePass pass, ShapeCache cache, in LayoutRect bounds, int radius, uint fill, uint border, int line)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(cache);
        var box = PixelBox.Of(bounds);
        if (box.IsEmpty)
        {
            return;
        }

        var edge = Visible(border) ? Math.Clamp(line, 0, Math.Min(box.Width, box.Height) >> 1) : 0;
        var round = Math.Min(Math.Min(radius, MostTile), Math.Min(box.Width, box.Height) >> 1);
        if (!Visible(fill) && edge == 0)
        {
            return;
        }

        if (round <= 0 || round < edge)
        {
            Square(pass, in box, fill, edge > 0 ? border : 0, edge);
            return;
        }

        Corners(pass, cache, in box, new(round, edge, fill, edge > 0 ? border : 0, Corner.TopLeft));
        Bands(pass, in box, round, fill, border, edge);
    }

    /// <summary>Fills a rounded box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces.</param>
    /// <param name="bounds">The box.</param>
    /// <param name="radius">The corner radius.</param>
    /// <param name="fill">The colour.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Fill(IFramePass pass, ShapeCache cache, in LayoutRect bounds, int radius, uint fill) =>
        Box(pass, cache, in bounds, radius, fill, 0, 0);

    /// <summary>Draws the outline of a rounded box, leaving its inside as it is.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces.</param>
    /// <param name="bounds">The box.</param>
    /// <param name="radius">The corner radius.</param>
    /// <param name="border">The outline colour.</param>
    /// <param name="line">The outline thickness.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Outline(IFramePass pass, ShapeCache cache, in LayoutRect bounds, int radius, uint border, int line) =>
        Box(pass, cache, in bounds, radius, 0, border, line);

    /// <summary>Draws a glyph centred in an area, with a stroke in proportion to its size.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces.</param>
    /// <param name="kind">The glyph.</param>
    /// <param name="area">The area; the glyph is as big as its shorter side.</param>
    /// <param name="color">The colour.</param>
    public static void Glyph(IFramePass pass, ShapeCache cache, GlyphKind kind, in LayoutRect area, uint color)
    {
        var size = (int)Math.Round(Math.Min(area.Width, area.Height));
        Glyph(pass, cache, kind, in area, color, Math.Max(1, (int)Math.Round(size / (double)StrokeParts)));
    }

    /// <summary>Draws a glyph centred in an area.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces.</param>
    /// <param name="kind">The glyph.</param>
    /// <param name="area">The area; the glyph is as big as its shorter side.</param>
    /// <param name="color">The colour.</param>
    /// <param name="stroke">The stroke thickness in device pixels.</param>
    public static void Glyph(IFramePass pass, ShapeCache cache, GlyphKind kind, in LayoutRect area, uint color, int stroke)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(cache);
        var size = (int)Math.Round(Math.Min(area.Width, area.Height));
        if (size <= 0 || kind == GlyphKind.None || !Visible(color))
        {
            return;
        }

        var x = Math.Round(area.X + ((area.Width - size) * Ink.Half));
        var y = Math.Round(area.Y + ((area.Height - size) * Ink.Half));

        // A glyph bigger than a tile is drawn from the largest tile, scaled up, with its stroke scaled down to match.
        var tile = Math.Min(size, MostTile);
        var tileStroke = tile == size ? stroke : Math.Max(1, (int)((long)stroke * tile / size));
        pass.DrawSurface(cache.Glyph(new(kind, tile, tileStroke, color)), new(x, y, size, size), tile != size);
    }

    /// <summary>Draws the soft shadow a box casts, around and a little below it. Draw it before the box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces.</param>
    /// <param name="bounds">The box.</param>
    /// <param name="radius">The box's corner radius.</param>
    /// <param name="reach">How far the shadow reaches.</param>
    /// <param name="color">The shadow at its darkest.</param>
    public static void Shadow(IFramePass pass, ShapeCache cache, in LayoutRect bounds, int radius, int reach, uint color)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(cache);
        var box = PixelBox.Of(bounds);
        if (box.IsEmpty || reach <= 0 || !Visible(color))
        {
            return;
        }

        var round = Math.Clamp(radius, 0, Math.Min(MostTile, Math.Min(box.Width, box.Height) >> 1));
        var drop = reach / DropParts;
        var top = box.Y + drop;
        var bottom = box.Y + box.Height + drop;
        var right = box.X + box.Width;
        var corner = reach + round;
        var across = box.Width - round - round;
        var down = bottom - top - round - round;
        Piece(pass, cache, new(reach, round, color, ShadowPart.TopLeft), new(box.X - reach, top - reach, corner, corner));
        Piece(pass, cache, new(reach, round, color, ShadowPart.TopRight), new(right - round, top - reach, corner, corner));
        Piece(pass, cache, new(reach, round, color, ShadowPart.BottomLeft), new(box.X - reach, bottom - round, corner, corner));
        Piece(pass, cache, new(reach, round, color, ShadowPart.BottomRight), new(right - round, bottom - round, corner, corner));
        if (across > 0)
        {
            // The strip the drop uncovers below the box is shadow at its darkest.
            Rect(pass, box.X + round, box.Y + box.Height, across, drop, color);
            Piece(pass, cache, new(reach, round, color, ShadowPart.Top), new(box.X + round, top - reach, across, reach));
            Piece(pass, cache, new(reach, round, color, ShadowPart.Bottom), new(box.X + round, bottom, across, reach));
        }

        if (down <= 0)
        {
            return;
        }

        Piece(pass, cache, new(reach, round, color, ShadowPart.Left), new(box.X - reach, top + round, reach, down));
        Piece(pass, cache, new(reach, round, color, ShadowPart.Right), new(right, top + round, reach, down));
    }

    /// <summary>Gets whether a colour shows at all.</summary>
    /// <param name="argb">The colour.</param>
    /// <returns><see langword="true"/> when its alpha is above zero.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Visible(uint argb) => argb > ColorMath.ColorMask;

    /// <summary>Places one piece of a shadow.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces.</param>
    /// <param name="key">The piece.</param>
    /// <param name="destination">Where it goes.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Piece(IFramePass pass, ShapeCache cache, in ShadowKey key, in LayoutRect destination) =>
        pass.DrawSurface(cache.Shadow(in key), in destination, false);

    /// <summary>Places the four corner tiles of a box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="cache">The cached pieces.</param>
    /// <param name="box">The box in whole pixels.</param>
    /// <param name="key">The top left corner; the others differ only in their corner.</param>
    private static void Corners(IFramePass pass, ShapeCache cache, in PixelBox box, CornerKey key)
    {
        var r = key.Radius;
        var right = box.X + box.Width - r;
        var bottom = box.Y + box.Height - r;
        pass.DrawSurface(cache.Corner(key), new(box.X, box.Y, r, r), false);
        pass.DrawSurface(cache.Corner(key with { Corner = Corner.TopRight }), new(right, box.Y, r, r), false);
        pass.DrawSurface(cache.Corner(key with { Corner = Corner.BottomLeft }), new(box.X, bottom, r, r), false);
        pass.DrawSurface(cache.Corner(key with { Corner = Corner.BottomRight }), new(right, bottom, r, r), false);
    }

    /// <summary>Fills the straight parts of a rounded box: the bands between the corners and the middle.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="box">The box in whole pixels.</param>
    /// <param name="round">The radius.</param>
    /// <param name="fill">The inside colour.</param>
    /// <param name="border">The outline colour.</param>
    /// <param name="line">The outline thickness, at most the radius.</param>
    private static void Bands(IFramePass pass, in PixelBox box, int round, uint fill, uint border, int line)
    {
        var across = box.Width - round - round;
        var bottom = box.Y + box.Height;
        if (across > 0)
        {
            var left = box.X + round;
            Rect(pass, left, box.Y, across, line, border);
            Rect(pass, left, box.Y + line, across, round - line, fill);
            Rect(pass, left, bottom - round, across, round - line, fill);
            Rect(pass, left, bottom - line, across, line, border);
        }

        var down = box.Height - round - round;
        if (down <= 0)
        {
            return;
        }

        var top = box.Y + round;
        Rect(pass, box.X, top, line, down, border);
        Rect(pass, box.X + line, top, box.Width - line - line, down, fill);
        Rect(pass, box.X + box.Width - line, top, line, down, border);
    }

    /// <summary>Draws a box with square corners.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="box">The box in whole pixels.</param>
    /// <param name="fill">The inside colour.</param>
    /// <param name="border">The outline colour.</param>
    /// <param name="line">The outline thickness.</param>
    private static void Square(IFramePass pass, in PixelBox box, uint fill, uint border, int line)
    {
        var bottom = box.Y + box.Height;
        var middle = box.Height - line - line;
        Rect(pass, box.X, box.Y, box.Width, line, border);
        Rect(pass, box.X, bottom - line, box.Width, line, border);
        Rect(pass, box.X, box.Y + line, line, middle, border);
        Rect(pass, box.X + box.Width - line, box.Y + line, line, middle, border);
        Rect(pass, box.X + line, box.Y + line, box.Width - line - line, middle, fill);
    }

    /// <summary>Fills a rectangle when it has area and its colour shows.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="argb">The colour.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Rect(IFramePass pass, int x, int y, int width, int height, uint argb)
    {
        if (width > 0 && height > 0 && Visible(argb))
        {
            pass.FillRect(new(x, y, width, height), argb);
        }
    }
}
