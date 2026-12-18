// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws menus as Breeze does: a rounded popup on the window colours over a soft shadow, rows highlighted with a rounded wash of
/// the accent, ticks in a column of their own, shortcuts faded against the end, and thin separators.
/// </summary>
public static class MenuPainter
{
    /// <summary>Measures a row.</summary>
    /// <param name="look">The look.</param>
    /// <param name="row">The row.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureRow(ControlLook look, in MenuRow row)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var shortcut = Labels.Width(look, row.Shortcut, look.Body);
        var width = metrics.Padding + metrics.IconSize + metrics.Spacing + Labels.Width(look, row.Text, look.Body)
            + (shortcut > 0 ? metrics.Padding + metrics.Padding + shortcut : 0) + metrics.Spacing + metrics.IconSize + metrics.Padding;
        return new(Math.Ceiling(width), metrics.RowHeight);
    }

    /// <summary>Gets the height of a separator row.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The height.</returns>
    public static int SeparatorHeight(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.Metrics.Spacing + look.Metrics.Spacing + look.Metrics.Line;
    }

    /// <summary>Draws the popup a menu's rows sit on, shadow first.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The popup.</param>
    public static void Popup(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var window = look.Palette.Window;
        var radius = look.Metrics.Radius;
        ShapePainter.Shadow(pass, look.Shapes, bounds, radius, look.Metrics.ShadowSize, Shades.Shadow(look.Palette));
        ShapePainter.Box(pass, look.Shapes, bounds, radius, window.Background, Shades.Separator(window), look.Metrics.Line);
    }

    /// <summary>Draws a row.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The row.</param>
    /// <param name="row">What it shows.</param>
    /// <param name="state">The state: hovered or focused highlights it, checked ticks it.</param>
    public static void Row(IFramePass pass, ControlLook look, in LayoutRect bounds, in MenuRow row, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var window = look.Palette.Window;
        var metrics = look.Metrics;
        if (row.IsHeading)
        {
            Heading(pass, look, bounds, row.Text);
            return;
        }

        var disabled = Shades.Has(state, ControlState.Disabled);
        if (!disabled && (Shades.Has(state, ControlState.Hovered) || Shades.Has(state, ControlState.Focused)))
        {
            var accent = look.Palette.Accent;
            ShapePainter.Box(pass, look.Shapes, bounds, metrics.SmallRadius, ColorMath.WithAlpha(accent, Shades.RowHighlightAlpha), accent, metrics.Line);
        }

        var ink = disabled ? window.InactiveForeground : window.Foreground;
        var icon = new LayoutRect(bounds.X + metrics.Padding, bounds.Y, metrics.IconSize, bounds.Height);
        PaintMark(pass, look, icon, row, state, ink);

        var end = new LayoutRect(bounds.Right - metrics.Padding - metrics.IconSize, bounds.Y, metrics.IconSize, bounds.Height);
        if (row.Submenu)
        {
            ShapePainter.Glyph(pass, look.Shapes, GlyphKind.ChevronRight, Square(end), ink);
        }

        var textLeft = icon.Right + metrics.Spacing;
        Labels.Leading(pass, look, new(textLeft, bounds.Y, Math.Max(0, end.X - textLeft), bounds.Height), row.Text, ink, look.Body);
        if (row.AccessKeyAt is { } at)
        {
            Labels.Underline(pass, look, textLeft, Labels.TopOf(look, bounds, look.Body), row.Text, at, ink);
        }

        Labels.Trailing(pass, look, new(textLeft, bounds.Y, Math.Max(0, end.X - metrics.Spacing - textLeft), bounds.Height), row.Shortcut, window.InactiveForeground, look.Body);
    }

    /// <summary>Draws a separator row.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The row.</param>
    public static void Separator(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var line = look.Metrics.Line;
        var y = Math.Round(bounds.Y + ((bounds.Height - line) * Ink.Half));
        pass.FillRect(new(bounds.X + look.Metrics.Padding, y, Math.Max(0, bounds.Width - look.Metrics.Padding - look.Metrics.Padding), line), Shades.Separator(look.Palette.Window));
    }

    /// <summary>Draws a title of a menu bar as a tool button, its access key underlined.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The title's bounds.</param>
    /// <param name="title">The title read for its access key.</param>
    /// <param name="state">The title's state.</param>
    public static void Title(IFramePass pass, ControlLook look, in LayoutRect bounds, in AccessText title, ControlState state)
    {
        ToolButtonPainter.Draw(pass, look, bounds, title.Shown, state);
        if (title.Index < 0)
        {
            return;
        }

        var left = Math.Round(bounds.X + ((bounds.Width - Labels.Width(look, title.Shown, look.Body)) * Ink.Half));
        Labels.Underline(pass, look, left, Labels.TopOf(look, bounds, look.Body), title.Shown, title.Index, Shades.ToolButton(look, state).Text);
    }

    /// <summary>Draws a heading row's text, quieter than the items under it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The row.</param>
    /// <param name="text">The heading.</param>
    private static void Heading(IFramePass pass, ControlLook look, in LayoutRect bounds, string text)
    {
        var padding = look.Metrics.Padding;
        var area = new LayoutRect(bounds.X + padding, bounds.Y, Math.Max(0, bounds.Width - padding - padding), bounds.Height);
        Labels.Leading(pass, look, area, text, look.Palette.Window.InactiveForeground, look.Strong);
    }

    /// <summary>Draws the leading check, radio dot, custom icon or glyph of a row.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="icon">The leading icon column.</param>
    /// <param name="row">The row.</param>
    /// <param name="state">The row's state.</param>
    /// <param name="ink">The foreground colour.</param>
    private static void PaintMark(IFramePass pass, ControlLook look, in LayoutRect icon, in MenuRow row, ControlState state, uint ink)
    {
        var ticked = row.Checkable && Shades.Has(state, ControlState.Checked);
        if (!ticked && row.Icon is { } custom)
        {
            custom.Paint(pass, Square(icon), ink);
            return;
        }

        if (!ticked && IconPainter.Find(look, row.IconName) is { } named && IconPainter.Draw(pass, look, named, Square(icon), ink))
        {
            return;
        }

        var mark = MarkOf(row, state);
        if (mark != GlyphKind.None)
        {
            ShapePainter.Glyph(pass, look.Shapes, mark, Square(icon), ink);
        }
    }

    /// <summary>Gets the mark before a row's text: a dot or a check when ticked, else its glyph.</summary>
    /// <param name="row">The row.</param>
    /// <param name="state">The row's state.</param>
    /// <returns>The mark, or <see cref="GlyphKind.None"/>.</returns>
    private static GlyphKind MarkOf(in MenuRow row, ControlState state)
    {
        if (!row.Checkable || !Shades.Has(state, ControlState.Checked))
        {
            return row.Glyph;
        }

        return row.IsRadio ? GlyphKind.Dot : GlyphKind.Check;
    }

    /// <summary>Gets the square of icon size centred down a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The square.</returns>
    private static LayoutRect Square(in LayoutRect column) =>
        new(column.X, Math.Round(column.Y + ((column.Height - column.Width) * Ink.Half)), column.Width, column.Width);
}
