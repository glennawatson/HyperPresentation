// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Draws a <see cref="SheetView"/> and plans its tiles: each sheet in view gets its paper, its preview until its sharp tiles cover
/// it, the tiles of the last sharp scale stretched while new ones render, then its tiles; missing tiles are asked for, those in
/// view first, then the rows just past the view, then previews of the sheets further on in the direction of scrolling. A frame that
/// would ask for nothing new skips the look-ahead. Nothing here allocates.
/// </summary>
public static class ElementSheetPainter
{
    /// <summary>How far past the view, in view heights, sheets are looked ahead to.</summary>
    private const double AheadViews = 0.75;

    /// <summary>The smallest change of the view's top that counts as scrolling one way.</summary>
    private const double DirectionTolerance = 0.5;

    /// <summary>How many sheets past the drawn ones get a preview, on the side the reader scrolls towards.</summary>
    private const int PreviewAhead = 24;

    /// <summary>How many sheets past the drawn ones get a preview, on the side the reader came from.</summary>
    private const int PreviewBehind = 8;

    /// <summary>Makes a colour opaque.</summary>
    private const uint Opaque = 0xFF000000U;

    /// <summary>The bit offset of a colour's opacity.</summary>
    private const int AlphaShift = 24;

    /// <summary>The opacity of a found mark's fill, so the text under it stays readable.</summary>
    private const uint FoundAlpha = 0x60;

    /// <summary>The opacity of the current mark's fill.</summary>
    private const uint CurrentAlpha = 0x99;

    /// <summary>How much of the text colour the space around the sheets takes.</summary>
    private const double BackdropMix = 0.08;

    /// <summary>How much of the text colour a sheet's edge takes.</summary>
    private const double EdgeMix = 0.25;

    /// <summary>Draws a view, its sheets, its scroll bars and its focus ring.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, SheetView view, ControlState state)
    {
        ElementSheets.Settle(host, view);
        var look = host.Look;
        var bounds = view.Bounds;
        var outer = host.Clip;
        var clip = Clipping.Within(bounds, outer);
        if (clip.Width <= 0 || clip.Height <= 0)
        {
            return;
        }

        var window = look.Palette.Window;
        pass.SetClip(clip);
        pass.FillRect(clip, ColorMath.Mix(window.Background, window.Foreground, BackdropMix));
        if (view.Source is { IsDisposed: false } source && view.Layout.Count > 0)
        {
            var viewport = new LayoutRect(view.ScrollX, view.ScrollY, bounds.Width, bounds.Height);
            if (view.Renderer is { } renderer)
            {
                _ = renderer.Collect();
                var stamp = new SheetViewStamp(source.Id, viewport, TileGrid.ToScaleKey(view.Layout.Options.Scale), view.Tone.Id);
                var generation = stamp == view.Requested ? view.Client.Generation : view.Client.Advance();
                view.Requested = stamp;
                var frame = new SheetFrame(pass, source, renderer, viewport, bounds.X - Math.Round(view.ScrollX), bounds.Y - Math.Round(view.ScrollY), generation, view.Tone);
                DrawSheets(look, view, frame);
            }
            else
            {
                DrawPapers(look, view, pass, viewport, bounds);
            }
        }

        DrawBars(pass, host, view);
        Clipping.Restore(pass, in outer);
        if (!Shades.Has(state, ControlState.Focused) || !host.FocusVisible)
        {
            return;
        }

        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, 0, window.FocusDecoration, look.Metrics.FocusLine);
    }

    /// <summary>Draws the sheets around the view, and remembers the scale once every sheet in view is sharp.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    private static void DrawSheets(ControlLook look, SheetView view, in SheetFrame frame)
    {
        var viewport = frame.Viewport;
        view.Layout.Within(viewport.Inflate(viewport.Width * AheadViews, viewport.Height * AheadViews), out var first, out var last);
        view.FrameComplete = true;
        view.Requests = 0;
        Direction(view, viewport.X + viewport.Y);
        var cache = frame.Renderer.Cache;
        var easing = view.Ease.IsRunning;
        var stamp = new SheetFrameStamp(frame.Generation, first, last, view.ScrollingDown, easing, cache.Count, cache.CurrentBytes, cache.PreviewBytes);

        // A frame that asked for nothing, with the same view and the same cache, would ask for nothing again.
        view.SkipLookAhead = view.LookAheadSettled && stamp == view.LastLookAhead;
        for (var sheet = first; sheet <= last && sheet >= 0; sheet++)
        {
            DrawSheet(look, view, frame, sheet);
        }

        if (!view.SkipLookAhead)
        {
            PreviewReach(view, frame, first, last);
        }

        view.LastLookAhead = stamp;
        view.LookAheadSettled = view.Requests == 0;
        if (easing)
        {
            return;
        }

        // Settled on a sheet, the sheets either side of it are prepared while the screen is served, for a source that prepares.
        if (frame.Source.PreparesNeighbours)
        {
            frame.Renderer.Neighbours.Visit(frame.Source, view.CurrentSheet, view.Layout.Options.Scale);
        }

        if (view.FrameComplete)
        {
            view.FallbackScale = view.Layout.Options.Scale;
        }
    }

    /// <summary>Draws the paper of the sheets in view, when there is no renderer to give their content.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="viewport">The part of the layout in view.</param>
    /// <param name="bounds">The view's box.</param>
    private static void DrawPapers(ControlLook look, SheetView view, IFramePass pass, in LayoutRect viewport, in LayoutRect bounds)
    {
        view.Layout.Within(viewport, out var first, out var last);
        for (var sheet = first; sheet <= last && sheet >= 0; sheet++)
        {
            var box = view.Layout.BoundsOf(sheet);
            Paper(look, pass, box with { X = box.X + bounds.X - Math.Round(view.ScrollX), Y = box.Y + bounds.Y - Math.Round(view.ScrollY) }, view.Tone);
        }
    }

    /// <summary>Works out which way the reader scrolls from where the view is, down and across together.</summary>
    /// <param name="view">The view.</param>
    /// <param name="top">The view's place, its left and top added.</param>
    private static void Direction(SheetView view, double top)
    {
        if (Math.Abs(top - view.LastTop) <= DirectionTolerance)
        {
            return;
        }

        view.ScrollingDown = top > view.LastTop;
        view.LastTop = top;
    }

    /// <summary>Draws one sheet: paper, preview, stand-in tiles, tiles and the overlay.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet.</param>
    private static void DrawSheet(ControlLook look, SheetView view, in SheetFrame frame, int sheet)
    {
        var box = view.Layout.BoundsOf(sheet);
        var visible = box.Intersects(frame.Viewport);
        if (visible)
        {
            Paper(look, frame.Pass, frame.ToWindow(box), frame.Tone);
        }

        SheetContent(view, frame, sheet, box, visible);
        if (!visible)
        {
            return;
        }

        var place = new SheetPlace(sheet, frame.ToWindow(box), view.Layout.Options.Scale);
        DrawMarks(look, frame.Pass, view.Marks, place);
        view.Overlay?.Paint(frame.Pass, place);
    }

    /// <summary>Draws the marks over one sheet in the selection and focus colours.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="marks">Every mark of the view.</param>
    /// <param name="place">Where the sheet is.</param>
    private static void DrawMarks(ControlLook look, IFramePass pass, IReadOnlyList<SheetMark> marks, in SheetPlace place)
    {
        if (marks.Count == 0)
        {
            return;
        }

        var selection = look.Palette.Selection.Background;
        var edge = look.Palette.Window.FocusDecoration;
        var line = look.Metrics.FocusLine;
        var scale = place.Scale;
        for (var at = 0; at < marks.Count; at++)
        {
            var mark = marks[at];
            var wide = mark.Kind == SheetMarkKind.Caret || mark.Width > 0;
            if (mark.Sheet != place.Sheet || !wide || !(mark.Height > 0))
            {
                continue;
            }

            var area = new LayoutRect(place.Bounds.X + (mark.X * scale), place.Bounds.Y + (mark.Y * scale), mark.Width * scale, mark.Height * scale);
            switch (mark.Kind)
            {
                case SheetMarkKind.Caret:
                {
                    pass.FillRect(new(Math.Round(area.X), area.Y, Math.Max(1D, Math.Round((double)line)), area.Height), edge);
                    break;
                }

                case SheetMarkKind.Found:
                {
                    pass.FillRect(area, Translucent(selection, FoundAlpha));
                    break;
                }

                case SheetMarkKind.Current:
                {
                    pass.FillRect(area, Translucent(selection, CurrentAlpha));
                    ShapePainter.Box(pass, look.Shapes, area, 0, 0, edge, line);
                    break;
                }

                default:
                {
                    ShapePainter.Box(pass, look.Shapes, area, 0, 0, edge, line);
                    break;
                }
            }
        }
    }

    /// <summary>Gives a colour the opacity asked for.</summary>
    /// <param name="argb">The colour.</param>
    /// <param name="alpha">The opacity, out of 255.</param>
    /// <returns>The colour with that opacity.</returns>
    private static uint Translucent(uint argb, uint alpha) => (argb & ~Opaque) | (alpha << AlphaShift);

    /// <summary>Draws a sheet's preview, stand-in tiles and tiles, and asks for those missing.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="box">The sheet in the layout.</param>
    /// <param name="visible">Whether the sheet is in view.</param>
    private static void SheetContent(SheetView view, in SheetFrame frame, int sheet, in LayoutRect box, bool visible)
    {
        var tiled = TryWindow(view, frame, sheet, box, visible, out var grid, out var window);
        var covered = tiled && visible && frame.Renderer.Cache.Covers(new(frame.Source.Id, sheet, grid.ScaleKey, frame.Tone.Id, 0, 0), window);
        Preview(view, frame, sheet, box, visible, visible && !covered);
        if (visible && tiled && !covered)
        {
            // Until the sharp tiles arrive, the last complete scale stands in, so the sheet does not flash blurry.
            view.FrameComplete = false;
            Fallback(view, frame, sheet, box, grid.ScaleKey);
        }

        if (!tiled)
        {
            return;
        }

        Tiles(view, frame, grid, window, visible);
        AheadRows(view, frame, sheet, box, window, visible);
    }

    /// <summary>Draws a sheet's paper with a fine edge round it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="box">The sheet in the window.</param>
    /// <param name="tone">The tone.</param>
    private static void Paper(ControlLook look, IFramePass pass, in LayoutRect box, SheetTone tone)
    {
        var line = look.Metrics.Line;
        var window = look.Palette.Window;
        pass.FillRect(new(box.X - line, box.Y - line, box.Width + line + line, box.Height + line + line), ColorMath.Mix(window.Background, window.Foreground, EdgeMix));
        pass.FillRect(box, Opaque | tone.Paper);
    }

    /// <summary>Draws a sheet's preview, asking for it when it is missing.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="box">The sheet in the layout.</param>
    /// <param name="visible">Whether the sheet is in view.</param>
    /// <param name="draw">Whether the sharp tiles leave part of the sheet for the preview.</param>
    private static void Preview(SheetView view, in SheetFrame frame, int sheet, in LayoutRect box, bool visible, bool draw)
    {
        var key = TileKey.Preview(frame.Source.Id, sheet, frame.Tone.Id);
        if (frame.Renderer.Cache.TryGet(key, out var surface))
        {
            if (draw)
            {
                frame.Pass.DrawSurface(surface, frame.ToWindow(box), true);
            }

            return;
        }

        AskPreview(view, frame, sheet, key, visible ? RenderPriority.VisiblePreview : RenderPriority.Prefetch);
    }

    /// <summary>Asks for a sheet's preview.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="key">The preview's key.</param>
    /// <param name="priority">The priority.</param>
    private static void AskPreview(SheetView view, in SheetFrame frame, int sheet, in TileKey key, RenderPriority priority)
    {
        var size = view.Layout.SizeOf(sheet);
        var scale = TileGrid.GetPreviewScale(size);
        TileGrid.GetSheetPixelSize(size, scale, out var width, out var height);
        view.Requests++;
        _ = frame.Renderer.Scheduler.Request(new(key, frame.Source, new(sheet, scale, 0, 0), width, height, priority, view.Client, frame.Generation, frame.Tone));
    }

    /// <summary>Finds the tiles of a sheet in the view, or in the area just past it when the sheet is out of view.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="box">The sheet in the layout.</param>
    /// <param name="visible">Whether the sheet is in view.</param>
    /// <param name="grid">The sheet's tiles.</param>
    /// <param name="window">The tiles in the area.</param>
    /// <returns><see langword="true"/> when the sheet needs tiles there; a small sheet uses only its preview.</returns>
    private static bool TryWindow(SheetView view, in SheetFrame frame, int sheet, in LayoutRect box, bool visible, out SheetGrid grid, out TileWindow window)
    {
        var scale = view.Layout.Options.Scale;
        var width = (int)box.Width;
        var height = (int)box.Height;
        var area = visible ? frame.Viewport : frame.Viewport.Inflate(frame.Viewport.Width * AheadViews, frame.Viewport.Height * AheadViews);
        var region = area.Intersect(box);
        grid = new(sheet, TileGrid.ToScaleKey(scale), scale, width, height, box.X, box.Y);
        if (width <= TileGrid.PreviewWidth || region.Width <= 0 || region.Height <= 0)
        {
            window = default;
            return false;
        }

        window = TileGrid.GetTileWindow(width, height, region.X - box.X, region.Y - box.Y, region.Right - box.X, region.Bottom - box.Y);
        return true;
    }

    /// <summary>Draws the cached tiles of a window and asks for missing ones, unless a zoom is easing.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="grid">The sheet's tiles.</param>
    /// <param name="window">The tiles to draw.</param>
    /// <param name="visible">Whether the sheet is in view; one out of view is only asked for.</param>
    private static void Tiles(SheetView view, in SheetFrame frame, in SheetGrid grid, in TileWindow window, bool visible)
    {
        var ask = !view.Ease.IsRunning;
        for (var row = window.FirstRow; row <= window.LastRow; row++)
        {
            for (var column = window.FirstColumn; column <= window.LastColumn; column++)
            {
                Tile(view, frame, grid, column, row, visible, ask);
            }
        }
    }

    /// <summary>Draws one tile, or asks for it when it is not cached.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="grid">The sheet's tiles.</param>
    /// <param name="column">The tile's column.</param>
    /// <param name="row">The tile's row.</param>
    /// <param name="visible">Whether to draw it as well as ask for it.</param>
    /// <param name="ask">Whether a missing tile is asked for.</param>
    private static void Tile(SheetView view, in SheetFrame frame, in SheetGrid grid, int column, int row, bool visible, bool ask)
    {
        var size = TileGrid.TileSize;
        var key = new TileKey(frame.Source.Id, grid.Sheet, grid.ScaleKey, frame.Tone.Id, (short)column, (short)row);
        TileGrid.GetTileSize(grid.PixelWidth, grid.PixelHeight, column, row, out var width, out var height);
        if (!frame.Renderer.Cache.TryGet(key, out var surface))
        {
            if (ask)
            {
                view.Requests++;
                var render = new SheetRender(grid.Sheet, grid.Scale, column * size, row * size);
                var priority = visible ? RenderPriority.Visible : RenderPriority.Prefetch;
                _ = frame.Renderer.Scheduler.Request(new(key, frame.Source, render, width, height, priority, view.Client, frame.Generation, frame.Tone));
            }

            return;
        }

        var box = new LayoutRect(grid.OriginX + (column * size), grid.OriginY + (row * size), width, height);
        if (visible && box.Intersects(frame.Viewport))
        {
            frame.Pass.DrawSurface(surface, frame.ToWindow(box), false);
        }
    }

    /// <summary>Asks for the rows of a sheet in view just past the view, before scrolling shows them.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="box">The sheet in the layout.</param>
    /// <param name="shown">The tiles already asked for to draw.</param>
    /// <param name="visible">Whether the sheet is in view.</param>
    private static void AheadRows(SheetView view, in SheetFrame frame, int sheet, in LayoutRect box, in TileWindow shown, bool visible)
    {
        if (!visible || view.Ease.IsRunning || view.SkipLookAhead || !TryWindow(view, frame, sheet, box, false, out var grid, out var window))
        {
            return;
        }

        for (var row = window.FirstRow; row <= window.LastRow; row++)
        {
            for (var column = window.FirstColumn; column <= window.LastColumn; column++)
            {
                if (!Contains(shown, column, row))
                {
                    Tile(view, frame, grid, column, row, false, true);
                }
            }
        }
    }

    /// <summary>Stretches the cached tiles of the last complete scale over the part of a sheet in view.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="box">The sheet in the layout.</param>
    /// <param name="scaleKey">The scale being drawn, which needs no stand-in.</param>
    private static void Fallback(SheetView view, in SheetFrame frame, int sheet, in LayoutRect box, int scaleKey)
    {
        var scale = view.FallbackScale;
        var fallbackKey = TileGrid.ToScaleKey(scale);
        if (scale <= 0 || fallbackKey == scaleKey)
        {
            return;
        }

        TileGrid.GetSheetPixelSize(view.Layout.SizeOf(sheet), scale, out var width, out var height);
        var region = frame.Viewport.Intersect(box);
        if (width <= TileGrid.PreviewWidth || region.Width <= 0 || region.Height <= 0)
        {
            return;
        }

        var size = TileGrid.TileSize;
        var unitX = box.Width / width;
        var unitY = box.Height / height;
        TileGrid.GetTileCounts(width, height, out var columns, out var rows);
        var firstColumn = Math.Clamp((int)((region.X - box.X) / unitX / size), 0, columns - 1);
        var lastColumn = Math.Clamp((int)((region.Right - box.X) / unitX / size), 0, columns - 1);
        var firstRow = Math.Clamp((int)((region.Y - box.Y) / unitY / size), 0, rows - 1);
        var lastRow = Math.Clamp((int)((region.Bottom - box.Y) / unitY / size), 0, rows - 1);
        var cache = frame.Renderer.Cache;
        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                if (!cache.TryGet(new(frame.Source.Id, sheet, fallbackKey, frame.Tone.Id, (short)column, (short)row), out var surface))
                {
                    continue;
                }

                var stand = new LayoutRect(box.X + (column * size * unitX), box.Y + (row * size * unitY), surface.Width * unitX, surface.Height * unitY);
                frame.Pass.DrawSurface(surface, frame.ToWindow(stand), true);
            }
        }
    }

    /// <summary>Keeps previews of the sheets around the drawn ones, nearest first and further ahead in the direction of scrolling.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="first">The first sheet drawn.</param>
    /// <param name="last">The last sheet drawn.</param>
    private static void PreviewReach(SheetView view, in SheetFrame frame, int first, int last)
    {
        // Settle clamps the scroll within the sheets and the window reaches past the view, so a document with sheets has one in reach.
        var down = view.ScrollingDown;
        var after = down ? PreviewAhead : PreviewBehind;
        var before = down ? PreviewBehind : PreviewAhead;
        for (var distance = 1; distance <= Math.Max(after, before); distance++)
        {
            if (distance <= after)
            {
                DistantPreview(view, frame, last + distance);
            }

            if (distance <= before)
            {
                DistantPreview(view, frame, first - distance);
            }
        }
    }

    /// <summary>Marks a sheet's preview as recently used, or asks for it at the lowest priority.</summary>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="sheet">The sheet, which may be past either end.</param>
    private static void DistantPreview(SheetView view, in SheetFrame frame, int sheet)
    {
        if ((uint)sheet >= (uint)view.Layout.Count)
        {
            return;
        }

        var key = TileKey.Preview(frame.Source.Id, sheet, frame.Tone.Id);
        if (!frame.Renderer.Cache.TryGet(key, out _))
        {
            AskPreview(view, frame, sheet, key, RenderPriority.PrefetchPreview);
        }
    }

    /// <summary>Gets whether a tile is in a window of tiles.</summary>
    /// <param name="window">The window.</param>
    /// <param name="column">The tile's column.</param>
    /// <param name="row">The tile's row.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Contains(in TileWindow window, int column, int row) =>
        row >= window.FirstRow && row <= window.LastRow && column >= window.FirstColumn && column <= window.LastColumn;

    /// <summary>Draws the scroll bars over the sheets' edges.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    private static void DrawBars(IFramePass pass, ElementHost host, SheetView view)
    {
        var look = host.Look;
        var layout = view.Layout;
        var bounds = view.Bounds;
        var pointer = host.PointerAt;
        var down = ElementSheets.BarDown(look, view);
        if (down.Width > 0)
        {
            var state = BarState(view, down, pointer, SheetDrag.Down);
            ScrollPainter.Draw(pass, look, down, view.ScrollY / layout.ExtentHeight, bounds.Height / layout.ExtentHeight, state);
        }

        var across = ElementSheets.BarAcross(look, view);
        if (across.Width > 0)
        {
            var state = BarState(view, across, pointer, SheetDrag.Across);
            ScrollPainter.Draw(pass, look, across, view.ScrollX / layout.ExtentWidth, bounds.Width / layout.ExtentWidth, state);
        }
    }

    /// <summary>Gets a scroll bar's state: pressed while dragged, hovered under the pointer.</summary>
    /// <param name="view">The view.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="pointer">Where the pointer is.</param>
    /// <param name="part">Which bar it is, as a drag names it.</param>
    /// <returns>The state.</returns>
    private static ControlState BarState(SheetView view, in LayoutRect bar, in LayoutRect pointer, SheetDrag part)
    {
        if (view.Dragging == part)
        {
            return ControlState.Pressed;
        }

        return bar.Contains(pointer.X, pointer.Y) ? ControlState.Hovered : ControlState.None;
    }
}
