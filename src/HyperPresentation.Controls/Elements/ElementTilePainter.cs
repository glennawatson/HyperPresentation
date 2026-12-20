// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Draws a tile view's rows: each tile's picture fitted in its square, its caption under it, and the current and pointed-at tiles lit.</summary>
public static class ElementTilePainter
{
    /// <summary>Draws one row of tiles.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="row">The row.</param>
    /// <param name="box">The row's box.</param>
    /// <param name="ink">The caption colour.</param>
    public static void DrawRow(IFramePass pass, ControlLook look, TileView tiles, int row, in LayoutRect box, uint ink)
    {
        var width = ElementRows.CellWidth(look, tiles);
        var first = row * tiles.Columns;
        var last = Math.Min(tiles.Tiles.Count, first + tiles.Columns);
        for (var index = first; index < last; index++)
        {
            var cell = new LayoutRect(Math.Round(box.X + ((index - first) * width)), box.Y, Math.Floor(width), box.Height);
            DrawTile(pass, look, tiles, index, cell, ink);
        }
    }

    /// <summary>Lets go the surfaces of pictures not drawn in the frame just drawn, and starts the next frame's count.</summary>
    /// <param name="tiles">The view.</param>
    public static void LetGo(TileView tiles)
    {
        var gone = tiles.Gone;
        foreach (var picture in tiles.Surfaces.Keys)
        {
            if (!tiles.Drawn.Contains(picture))
            {
                gone.Add(picture);
            }
        }

        foreach (var picture in gone)
        {
            if (tiles.Surfaces.Remove(picture, out var surface))
            {
                surface.Dispose();
            }
        }

        gone.Clear();
        tiles.Drawn.Clear();
    }

    /// <summary>Draws one tile.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="index">The tile.</param>
    /// <param name="cell">The tile's box.</param>
    /// <param name="ink">The caption colour.</param>
    private static void DrawTile(IFramePass pass, ControlLook look, TileView tiles, int index, in LayoutRect cell, uint ink)
    {
        var metrics = look.Metrics;
        var palette = look.Palette;
        var inset = metrics.Line + metrics.Line;
        var lit = cell.Inflate(-inset, -inset);
        if (index == tiles.SelectedIndex)
        {
            ShapePainter.Box(pass, look.Shapes, lit, metrics.Radius, ColorMath.WithAlpha(palette.Accent, Shades.RowHighlightAlpha + Shades.RowHighlightAlpha), palette.Accent, metrics.FocusLine);
        }
        else if (index == tiles.HoverTile)
        {
            ShapePainter.Box(pass, look.Shapes, lit, metrics.Radius, ColorMath.WithAlpha(palette.Accent, Shades.RowHighlightAlpha), 0, 0);
        }

        var tile = tiles.Tiles[index];
        var square = new LayoutRect(cell.X + metrics.Padding, cell.Y + metrics.Padding, tiles.TileSize, tiles.TileSize);
        if (tile.Image is { IsComplete: true } image)
        {
            var place = ElementImages.Fit(square, image);
            pass.DrawSurface(SurfaceOf(look, tiles, image), place, place.Width < image.Width || place.Height < image.Height);
        }

        var caption = new LayoutRect(cell.X + inset, square.Bottom, Math.Max(0, cell.Width - inset - inset), metrics.RowHeight);
        Labels.Centered(pass, look, caption, tile.Caption, ink, look.Body);
        if (!tiles.IsMultiSelect)
        {
            return;
        }

        var mark = tiles.IsChecked(index) ? ControlState.Checked : ControlState.None;
        CheckPainter.CheckBox(pass, look, ElementRows.CheckBoxBounds(look, cell), string.Empty, tiles.IsEnabled ? mark : mark | ControlState.Disabled);
    }

    /// <summary>Gets a picture's surface, making it when the picture is new to the view or the backend changed.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tiles">The view.</param>
    /// <param name="image">The picture.</param>
    /// <returns>The surface.</returns>
    private static IRenderSurface SurfaceOf(ControlLook look, TileView tiles, ImagePixels image)
    {
        var maker = look.Shapes.Surfaces;
        if (!ReferenceEquals(tiles.SurfaceMaker, maker))
        {
            foreach (var old in tiles.Surfaces.Values)
            {
                old.Dispose();
            }

            tiles.Surfaces.Clear();
            tiles.SurfaceMaker = maker;
        }

        _ = tiles.Drawn.Add(image);
        if (tiles.Surfaces.TryGetValue(image, out var kept))
        {
            return kept;
        }

        var surface = ElementImages.Upload(maker, image);
        tiles.Surfaces[image] = surface;
        return surface;
    }
}
