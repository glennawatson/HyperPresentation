// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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
    internal const int Weeks = 6;

    /// <summary>The days in a week.</summary>
    private const int Days = 7;

    /// <summary>The days in the longest month.</summary>
    private const int LongestMonth = 31;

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

    /// <summary>Gets a day cell's box.</summary>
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
        return new(Math.Round(grid.X + ((cell - (row * Days)) * side)), Math.Round(grid.Y + (row * side)), Math.Floor(side), Math.Floor(side));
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
    public static void DrawDay(IFramePass pass, ControlLook look, in LayoutRect cell, int day, DayMarks marks)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(day, LongestMonth);
        var palette = look.Palette;
        var inset = look.Metrics.Line + look.Metrics.Line;
        var round = cell.Inflate(-inset, -inset);
        var radius = (int)round.Height >> 1;
        var chosen = Has(marks, DayMarks.Chosen);
        var accent = Shades.Check(look, ControlState.Checked);
        if (chosen)
        {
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

        var ink = Has(marks, DayMarks.Outside) ? palette.View.InactiveForeground : palette.View.Foreground;
        Labels.Centered(pass, look, cell, Numbers[day], chosen ? accent.Text : ink, look.Body);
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
