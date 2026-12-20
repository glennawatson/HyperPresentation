// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Lays out and draws a month: the month's name between page-turn buttons, a row of day initials, then six weeks of round day cells.
/// The chosen day is filled with the accent, today has a ring, and days of the months either side are faint.
/// </summary>
public static class CalendarPainter
{
    /// <summary>The weeks shown, enough for any month.</summary>
    /// <remarks>Internal: it must stay a constant, because another file builds a constant from it, and a public constant is rejected by the analyzer.</remarks>
    internal const int Weeks = 6;

    /// <summary>The days in a week.</summary>
    private const int Days = 7;

    /// <summary>The days in the longest month.</summary>
    private const int LongestMonth = 31;

    /// <summary>How much of the faint ink a blocked day keeps, so it reads fainter than a day of another month.</summary>
    private const double BlockedAlpha = 0.5;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>The marked-day dot's width, in lines.</summary>
    private const int DotLines = 3;

    /// <summary>Gets the day numbers, made once.</summary>
    private static readonly string[] Numbers = MakeNumbers();

    /// <summary>Measures a month.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var cell = metrics.ControlHeight;
        var edge = metrics.Spacing + metrics.Spacing;
        return new((cell * Days) + edge, metrics.ControlHeight + metrics.RowHeight + (cell * Weeks) + edge);
    }

    /// <summary>Gets the button that turns to the month before.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The calendar.</param>
    /// <returns>The button.</returns>
    public static LayoutRect PreviousBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = look.Metrics.ControlHeight;
        return new(bounds.X + look.Metrics.Spacing, bounds.Y + look.Metrics.Spacing, side, side);
    }

    /// <summary>Gets the button that turns to the month after.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The calendar.</param>
    /// <returns>The button.</returns>
    public static LayoutRect NextBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = look.Metrics.ControlHeight;
        return new(bounds.Right - look.Metrics.Spacing - side, bounds.Y + look.Metrics.Spacing, side, side);
    }

    /// <summary>
    /// Gets a day cell's box. Each edge is rounded from its place in the grid, not from the cell's size, so a cell's far edge is exactly
    /// the next cell's near edge at any width and a run of cells has no seam.
    /// </summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The calendar.</param>
    /// <param name="cell">The cell, from 0 to 41, across then down.</param>
    /// <returns>The cell.</returns>
    public static LayoutRect CellBounds(ControlLook look, in LayoutRect bounds, int cell)
    {
        ArgumentNullException.ThrowIfNull(look);
        var grid = GridBounds(look, bounds);
        var side = grid.Width / Days;
        var row = cell / Days;
        var column = cell - (row * Days);
        var left = Math.Round(grid.X + (column * side));
        var top = Math.Round(grid.Y + (row * side));
        return new(left, top, Math.Round(grid.X + ((column + 1) * side)) - left, Math.Round(grid.Y + ((row + 1) * side)) - top);
    }

    /// <summary>Gets the day cell under a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The calendar.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The cell, or -1.</returns>
    public static int CellAt(ControlLook look, in LayoutRect bounds, double x, double y)
    {
        var grid = GridBounds(look, bounds);
        if (!grid.Contains(x, y))
        {
            return -1;
        }

        // The grid is exactly six weeks of square cells, so a point inside it is in a cell; the clamps keep rounding at the far edges in the last one.
        var side = grid.Width / Days;
        var row = Math.Min((int)((y - grid.Y) / side), Weeks - 1);
        var column = Math.Min((int)((x - grid.X) / side), Days - 1);
        return (row * Days) + column;
    }

    /// <summary>Draws the month's name, the page-turn buttons and the day initials.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The calendar.</param>
    /// <param name="title">The month's name.</param>
    /// <param name="initials">The day initials in the order shown.</param>
    /// <param name="state">The calendar's state.</param>
    public static void DrawHeading(IFramePass pass, ControlLook look, in LayoutRect bounds, string title, ReadOnlySpan<string> initials, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var previous = PreviousBounds(look, bounds);
        var next = NextBounds(look, bounds);
        var ink = Shades.Has(state, ControlState.Disabled) ? look.Palette.View.InactiveForeground : look.Palette.Window.Foreground;
        ButtonPainter.GlyphIn(pass, look, previous, GlyphKind.ChevronLeft, ink);
        ButtonPainter.GlyphIn(pass, look, next, GlyphKind.ChevronRight, ink);
        Labels.Centered(pass, look, new(previous.Right, previous.Y, Math.Max(0, next.X - previous.Right), previous.Height), title, ink, look.Strong);
        var grid = GridBounds(look, bounds);
        var side = grid.Width / Days;
        var row = new LayoutRect(grid.X, grid.Y - look.Metrics.RowHeight, side, look.Metrics.RowHeight);
        for (var i = 0; i < initials.Length; i++)
        {
            Labels.Centered(pass, look, row with { X = Math.Round(grid.X + (i * side)) }, initials[i], look.Palette.View.InactiveForeground, look.Body);
        }
    }

    /// <summary>Draws one day.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The day's cell.</param>
    /// <param name="day">The day of the month, from 1 to 31.</param>
    /// <param name="marks">How the day is marked.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="day"/> is not a day of a month.</exception>
    public static void DrawDay(IFramePass pass, ControlLook look, in LayoutRect cell, [Range(1, LongestMonth)] int day, DayMarks marks)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(day, LongestMonth);
        var inset = look.Metrics.Line + look.Metrics.Line;
        var round = cell.Inflate(-inset, -inset);
        DrawBand(pass, look, cell, round, marks);
        DrawShapes(pass, look, cell, round, marks);
        DrawNumber(pass, look, cell, round, day, marks);
    }

    /// <summary>Draws the circles of a day: the chosen fill, the hover light, today's ring and the keyboard's ring.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The day's cell.</param>
    /// <param name="round">The box of the day's circle.</param>
    /// <param name="marks">How the day is marked.</param>
    private static void DrawShapes(IFramePass pass, ControlLook look, in LayoutRect cell, in LayoutRect round, DayMarks marks)
    {
        var palette = look.Palette;
        var radius = (int)round.Height >> 1;
        var chosen = Has(marks, DayMarks.Chosen);
        if (chosen)
        {
            var accent = Shades.Check(look, ControlState.Checked);
            ShapePainter.Box(pass, look.Shapes, round, radius, accent.Fill, accent.Outline, accent.Line);
        }
        else if (Has(marks, DayMarks.Hovered))
        {
            ShapePainter.Box(pass, look.Shapes, round, radius, ColorMath.WithAlpha(palette.Accent, Shades.RowHighlightAlpha), 0, 0);
        }

        if (Has(marks, DayMarks.Today) && !chosen)
        {
            ShapePainter.Box(pass, look.Shapes, round, radius, 0, palette.Accent, look.Metrics.Line);
        }

        if (Has(marks, DayMarks.Keyboard))
        {
            ShapePainter.Box(pass, look.Shapes, cell, (int)cell.Height >> 1, 0, palette.View.FocusDecoration, look.Metrics.FocusLine);
        }
    }

    /// <summary>Draws a day's number, bold with a dot under it when the day is marked.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The day's cell.</param>
    /// <param name="round">The box of the day's circle.</param>
    /// <param name="day">The day of the month.</param>
    /// <param name="marks">How the day is marked.</param>
    private static void DrawNumber(IFramePass pass, ControlLook look, in LayoutRect cell, in LayoutRect round, int day, DayMarks marks)
    {
        var palette = look.Palette;
        var accent = Shades.Check(look, ControlState.Checked);
        var chosen = Has(marks, DayMarks.Chosen);
        var ink = Has(marks, DayMarks.Outside) ? palette.View.InactiveForeground : palette.View.Foreground;
        if (Has(marks, DayMarks.Blocked))
        {
            ink = ColorMath.WithAlpha(palette.View.InactiveForeground, BlockedAlpha);
        }

        var marked = Has(marks, DayMarks.Marked);
        Labels.Centered(pass, look, cell, Numbers[day], chosen ? accent.Text : ink, marked ? look.Strong : look.Body);
        if (marked)
        {
            DrawDot(pass, look, round, chosen ? accent.Text : palette.Accent);
        }
    }

    /// <summary>Draws the band a day in a chosen run sits on: the whole cell inside the run, the inner half at its ends.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The day's cell.</param>
    /// <param name="round">The box of the day's circle, which sets the band's height.</param>
    /// <param name="marks">How the day is marked.</param>
    private static void DrawBand(IFramePass pass, ControlLook look, in LayoutRect cell, in LayoutRect round, DayMarks marks)
    {
        var half = Math.Floor(cell.Width * Half);
        var band = marks switch
        {
            _ when Has(marks, DayMarks.InRange) => round with { X = cell.X, Width = cell.Width },
            _ when Has(marks, DayMarks.RangeStart) => round with { X = cell.X + half, Width = cell.Width - half },
            _ when Has(marks, DayMarks.RangeEnd) => round with { X = cell.X, Width = half },
            _ => default,
        };

        if (band.Width > 0)
        {
            pass.FillRect(band, ColorMath.WithAlpha(look.Palette.Accent, Shades.RowHighlightAlpha));
        }
    }

    /// <summary>Draws the dot under a marked day's number.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="round">The box of the day's circle.</param>
    /// <param name="color">The dot's colour.</param>
    private static void DrawDot(IFramePass pass, ControlLook look, in LayoutRect round, uint color)
    {
        var line = look.Metrics.Line;
        var size = line * DotLines;
        var dot = new LayoutRect(Math.Round(round.X + ((round.Width - size) * Half)), round.Bottom - size - line - line, size, size);
        ShapePainter.Box(pass, look.Shapes, dot, size >> 1, color, 0, 0);
    }

    /// <summary>Gets the box the weeks are drawn in, under the heading and the day initials.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The calendar.</param>
    /// <returns>The box.</returns>
    private static LayoutRect GridBounds(ControlLook look, in LayoutRect bounds)
    {
        var metrics = look.Metrics;
        var top = bounds.Y + metrics.Spacing + metrics.ControlHeight + metrics.RowHeight;
        var width = Math.Max(0, bounds.Width - metrics.Spacing - metrics.Spacing);
        return new(bounds.X + metrics.Spacing, top, width, width / Days * Weeks);
    }

    /// <summary>Gets whether a mark is set.</summary>
    /// <param name="marks">The marks.</param>
    /// <param name="mark">The mark.</param>
    /// <returns><see langword="true"/> when it is set.</returns>
    private static bool Has(DayMarks marks, DayMarks mark) => (marks & mark) != 0;

    /// <summary>Makes the day numbers, from 0 to 31.</summary>
    /// <returns>The numbers.</returns>
    private static string[] MakeNumbers()
    {
        var numbers = new string[LongestMonth + 1];
        for (var i = 0; i < numbers.Length; i++)
        {
            numbers[i] = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return numbers;
    }
}
