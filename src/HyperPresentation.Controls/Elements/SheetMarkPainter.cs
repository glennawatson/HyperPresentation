// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Draws the marks of a <see cref="SheetView"/> over one sheet, in the theme's colours or a mark's own. Nothing here allocates.</summary>
internal static class SheetMarkPainter
{
    /// <summary>The side of a grip, at a display scale of one.</summary>
    private const double GripSide = 7;

    /// <summary>Halves, for middles.</summary>
    private const double Half = 0.5;

    /// <summary>The grips along a side of an area: one at each end and one in the middle.</summary>
    private const int GripsAlong = 3;

    /// <summary>The sides an ellipse is drawn with.</summary>
    private const int EllipseSides = 64;

    /// <summary>The most steps a slanted line is drawn in.</summary>
    private const double MostSteps = 4096;

    /// <summary>The height of a line of text, as a share of its size.</summary>
    private const double LineSpan = 1.25;

    /// <summary>The largest size a text is drawn at, in pixels, however far the sheets are zoomed in.</summary>
    private const double MostTextSize = 512;

    /// <summary>The bits of a colour that are not its opacity.</summary>
    private const uint ColorBits = 0x00FFFFFFU;

    /// <summary>The bit offset of a colour's opacity.</summary>
    private const int AlphaShift = 24;

    /// <summary>The opacity of a found mark's fill, so the text under it stays readable.</summary>
    private const uint FoundAlpha = 0x60;

    /// <summary>The opacity of the current mark's fill.</summary>
    private const uint CurrentAlpha = 0x73;

    /// <summary>The opacity of what covers a sheet around a surrounded area.</summary>
    private const uint SurroundAlpha = 0xB0;

    /// <summary>How much of the text colour that cover takes, so it shows on blank paper too.</summary>
    private const double SurroundMix = 0.25;

    /// <summary>Draws the marks that are on a sheet.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="view">The view, with every mark.</param>
    /// <param name="place">Where the sheet is.</param>
    internal static void Draw(ControlLook look, IFramePass pass, SheetView view, in SheetPlace place)
    {
        var marks = view.Marks;
        for (var at = 0; at < marks.Count; at++)
        {
            var mark = marks[at];
            if (mark.Sheet == place.Sheet && HasSize(mark))
            {
                Mark(look, pass, view, mark, place);
            }
            else if (mark.Kind == SheetMarkKind.Surround && HasSize(mark))
            {
                pass.FillRect(place.Bounds, Cover(look, mark));
            }
        }
    }

    /// <summary>Gets whether a mark has the size its kind needs: a line may lie flat or run back, and a caret and a label need no width.</summary>
    /// <param name="mark">The mark.</param>
    /// <returns><see langword="true"/> when it can be drawn.</returns>
    private static bool HasSize(in SheetMark mark) => mark.Kind switch
    {
        SheetMarkKind.Line => double.IsFinite(mark.Width) && double.IsFinite(mark.Height),
        SheetMarkKind.Label => !string.IsNullOrEmpty(mark.Text),
        SheetMarkKind.Text => mark.Height > 0 && !string.IsNullOrEmpty(mark.Text),
        SheetMarkKind.Picture => mark.Width > 0 && mark.Height > 0 && mark.Picture is { IsComplete: true },
        SheetMarkKind.Caret => mark.Height > 0,
        _ => mark.Width > 0 && mark.Height > 0,
    };

    /// <summary>Draws one mark.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="view">The view.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="place">Where the sheet is.</param>
    private static void Mark(ControlLook look, IFramePass pass, SheetView view, in SheetMark mark, in SheetPlace place)
    {
        var span = new LayoutRect(mark.X, mark.Y, mark.Width, mark.Height);
        var area = mark.Kind == SheetMarkKind.Line ? SheetRotations.Directed(place, span) : place.ToWindow(span);
        var selection = look.Palette.Selection.Background;
        var edge = mark.Color == 0 ? look.Palette.Window.FocusDecoration : mark.Color;
        var line = mark.Thickness > 0 ? Math.Max(1, (int)Math.Round(mark.Thickness * look.Metrics.DisplayScale)) : look.Metrics.FocusLine;
        switch (mark.Kind)
        {
            case SheetMarkKind.Found:
            {
                pass.FillRect(area, Over(mark.Color, selection, FoundAlpha));
                break;
            }

            case SheetMarkKind.Current:
            {
                pass.FillRect(area, Over(mark.Color, selection, CurrentAlpha));

                // The edge goes round the outside, as a line of small text is hardly taller than the edge itself.
                ShapePainter.Box(pass, look.Shapes, new(area.X - line, area.Y - line, area.Width + line + line, area.Height + line + line), 0, 0, edge, line);
                break;
            }

            case SheetMarkKind.Fill:
            {
                pass.FillRect(area, edge);
                break;
            }

            case SheetMarkKind.Caret:
            {
                pass.FillRect(
                    SheetRotations.IsSideways(place.Rotation) ? new(area.X, Math.Round(area.Y), area.Width, Math.Max(1, line)) : new(Math.Round(area.X), area.Y, Math.Max(1, line), area.Height),
                    edge);
                break;
            }

            case SheetMarkKind.Underline:
            {
                pass.FillRect(SheetRotations.FootOf(area, line, place.Rotation), edge);
                break;
            }

            case SheetMarkKind.Surround:
            {
                Surround(pass, place.Bounds, area, Cover(look, mark));
                break;
            }

            case SheetMarkKind.Label or SheetMarkKind.Text:
            {
                // Text is drawn level whichever way the sheet is turned, from the corner it has on screen.
                Text(look, pass, mark, SheetRotations.IsSideways(place.Rotation) ? new(area.X, area.Y, area.Height, area.Width) : area);
                break;
            }

            case SheetMarkKind.Picture:
            {
                SheetPictures.Draw(pass, look.Shapes.Surfaces, view, mark.Picture!, area);
                break;
            }

            default:
            {
                Edge(look, pass, mark.Kind, area, edge, line);
                break;
            }
        }
    }

    /// <summary>Draws a mark that is text: a label in its own box at the size of the window's text, or a text as tall as the mark.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="mark">The mark.</param>
    /// <param name="area">The mark in the window.</param>
    private static void Text(ControlLook look, IFramePass pass, in SheetMark mark, in LayoutRect area)
    {
        var text = mark.Text!;
        if (mark.Kind == SheetMarkKind.Label)
        {
            var size = TooltipPainter.Measure(look, text);
            TooltipPainter.Draw(pass, look, new(Math.Round(area.X), Math.Round(area.Y), size.Width, size.Height), text);
            return;
        }

        var height = (int)Math.Clamp(Math.Round(area.Height / LineSpan), 1, MostTextSize);
        Labels.Leading(pass, look, area, text, mark.Color == 0 ? look.Palette.Window.Foreground : mark.Color, new(height, TextWeight.Normal));
    }

    /// <summary>Draws a mark that is all edge: a line, an ellipse, or a box with or without grips.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="area">The mark in the window.</param>
    /// <param name="color">The colour.</param>
    /// <param name="line">The thickness.</param>
    private static void Edge(ControlLook look, IFramePass pass, SheetMarkKind kind, in LayoutRect area, uint color, int line)
    {
        switch (kind)
        {
            case SheetMarkKind.Line:
            {
                Line(pass, area, color, line);
                break;
            }

            case SheetMarkKind.Ellipse:
            {
                Ellipse(pass, area, color, line);
                break;
            }

            default:
            {
                ShapePainter.Box(pass, look.Shapes, area, 0, 0, color, line);
                if (kind == SheetMarkKind.Handles)
                {
                    Grips(look, pass, area, color);
                }

                break;
            }
        }
    }

    /// <summary>Gets a fill: the mark's own colour as it is, or a theme colour at an opacity.</summary>
    /// <param name="own">The mark's colour, or 0.</param>
    /// <param name="theme">The theme's colour.</param>
    /// <param name="alpha">The opacity the theme's colour takes, out of 255.</param>
    /// <returns>The colour.</returns>
    private static uint Over(uint own, uint theme, uint alpha) => own == 0 ? (theme & ColorBits) | (alpha << AlphaShift) : own;

    /// <summary>Gets the colour that covers what a surrounded area leaves out.</summary>
    /// <param name="look">The look.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>The colour.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static uint Cover(ControlLook look, in SheetMark mark) =>
        Over(mark.Color, ColorMath.Mix(look.Palette.Window.Background, look.Palette.Window.Foreground, SurroundMix), SurroundAlpha);

    /// <summary>Covers a sheet around an area, as a reading guide dims the lines not being read.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="sheet">The sheet in the window.</param>
    /// <param name="area">The area left as it is.</param>
    /// <param name="color">The colour of the cover.</param>
    private static void Surround(IFramePass pass, in LayoutRect sheet, in LayoutRect area, uint color)
    {
        var left = Math.Clamp(area.X, sheet.X, sheet.Right);
        var right = Math.Clamp(area.Right, left, sheet.Right);
        var top = Math.Clamp(area.Y, sheet.Y, sheet.Bottom);
        var bottom = Math.Clamp(area.Bottom, top, sheet.Bottom);
        pass.FillRect(new(sheet.X, sheet.Y, sheet.Width, top - sheet.Y), color);
        pass.FillRect(new(sheet.X, bottom, sheet.Width, sheet.Bottom - bottom), color);
        pass.FillRect(new(sheet.X, top, left - sheet.X, bottom - top), color);
        pass.FillRect(new(right, top, sheet.Right - right, bottom - top), color);
    }

    /// <summary>Draws the eight grips of an area, at its corners and the middles of its sides.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="area">The area.</param>
    /// <param name="color">The colour of their edges.</param>
    private static void Grips(ControlLook look, IFramePass pass, in LayoutRect area, uint color)
    {
        var side = Math.Round(GripSide * look.Metrics.DisplayScale);
        var fill = look.Palette.Window.Background;
        for (var at = 0; at < GripsAlong * GripsAlong; at++)
        {
            var column = at % GripsAlong;
            var row = at / GripsAlong;
            if (column == 1 && row == 1)
            {
                continue;
            }

            var x = Math.Round(area.X + (area.Width * column * Half) - (side * Half));
            var y = Math.Round(area.Y + (area.Height * row * Half) - (side * Half));
            ShapePainter.Box(pass, look.Shapes, new(x, y, side, side), 0, fill, color, look.Metrics.Line);
        }
    }

    /// <summary>Draws an ellipse's edge as short lines round it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="area">The box it fills.</param>
    /// <param name="color">The colour.</param>
    /// <param name="line">The thickness.</param>
    private static void Ellipse(IFramePass pass, in LayoutRect area, uint color, int line)
    {
        var across = area.Width * Half;
        var down = area.Height * Half;
        var x = area.Right;
        var y = area.Y + down;
        for (var side = 1; side <= EllipseSides; side++)
        {
            var (sine, cosine) = Math.SinCos(side * Math.Tau / EllipseSides);
            var nextX = area.X + across + (across * cosine);
            var nextY = area.Y + down + (down * sine);
            Line(pass, new(x, y, nextX - x, nextY - y), color, line);
            x = nextX;
            y = nextY;
        }
    }

    /// <summary>Draws a line from a box's corner to the one across it, as steps along its longer way.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="span">Where it starts, and how far it goes each way, which may be back.</param>
    /// <param name="color">The colour.</param>
    /// <param name="line">The thickness.</param>
    private static void Line(IFramePass pass, in LayoutRect span, uint color, int line)
    {
        var isFlat = Math.Abs(span.Width) >= Math.Abs(span.Height);
        var length = isFlat ? span.Width : span.Height;
        var rise = isFlat ? span.Height : span.Width;
        var steps = (int)Math.Clamp(Math.Min(Math.Abs(rise), Math.Abs(length)), 1, MostSteps);
        var run = length / steps;
        var along = isFlat ? span.X : span.Y;
        var beside = (isFlat ? span.Y : span.X) - (line * Half);
        for (var step = 0; step < steps; step++)
        {
            var start = along + (run * step);
            var from = Math.Min(start, start + run);
            var level = Math.Round(beside + (rise * (step + Half) / steps));
            var size = Math.Max(1, Math.Abs(run));
            pass.FillRect(isFlat ? new(from, level, size, line) : new(level, from, line, size), color);
        }
    }
}
