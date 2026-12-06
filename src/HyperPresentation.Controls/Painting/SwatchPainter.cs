// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Lays out and draws colour swatches: round, in rows, the chosen one ringed and ticked in a colour that reads on it.</summary>
public static class SwatchPainter
{
    /// <summary>The contrast a tick keeps against its swatch.</summary>
    private const double TickContrast = 3;

    /// <summary>Measures a set of swatches.</summary>
    /// <param name="look">The look.</param>
    /// <param name="count">The swatches.</param>
    /// <param name="columns">The swatches in a row.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, int count, int columns)
    {
        ArgumentNullException.ThrowIfNull(look);
        var cell = look.Metrics.ControlHeight;
        var across = Math.Max(1, Math.Min(count, columns));
        var rows = (Math.Max(0, count) + columns - 1) / Math.Max(1, columns);
        return new(across * cell, Math.Max(1, rows) * cell);
    }

    /// <summary>Gets a swatch's cell.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The set.</param>
    /// <param name="index">The swatch.</param>
    /// <param name="columns">The swatches in a row.</param>
    /// <returns>The cell.</returns>
    public static LayoutRect Bounds(ControlLook look, in LayoutRect bounds, int index, int columns)
    {
        ArgumentNullException.ThrowIfNull(look);
        var cell = look.Metrics.ControlHeight;
        var row = index / columns;
        return new(bounds.X + ((index - (row * columns)) * cell), bounds.Y + (row * cell), cell, cell);
    }

    /// <summary>Gets the swatch under a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The set.</param>
    /// <param name="count">The swatches.</param>
    /// <param name="columns">The swatches in a row.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The swatch, or -1.</returns>
    public static int At(ControlLook look, in LayoutRect bounds, int count, int columns, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(look);
        var cell = look.Metrics.ControlHeight;
        if (!bounds.Contains(x, y))
        {
            return -1;
        }

        var column = (int)((x - bounds.X) / cell);
        var index = ((int)((y - bounds.Y) / cell) * columns) + column;
        return column < columns && index < count ? index : -1;
    }

    /// <summary>Draws one swatch.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The swatch's cell.</param>
    /// <param name="argb">The colour.</param>
    /// <param name="state">The swatch's state: checked when chosen, hovered under the pointer, focused when the keyboard is on it.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect cell, uint argb, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var ring = metrics.FocusLine + metrics.Line;
        var swatch = cell.Inflate(-ring - metrics.Line, -ring - metrics.Line);
        var palette = look.Palette;
        ShapePainter.Box(pass, look.Shapes, swatch, (int)swatch.Height >> 1, argb, Shades.Separator(palette.Window), metrics.Line);
        var chosen = Shades.Has(state, ControlState.Checked);
        if (chosen || Shades.Has(state, ControlState.Hovered) || Shades.Has(state, ControlState.Focused))
        {
            var outer = cell.Inflate(-metrics.Line, -metrics.Line);
            var color = chosen || Shades.Has(state, ControlState.Focused) ? palette.Window.FocusDecoration : ColorMath.WithAlpha(palette.Accent, Shades.RowHighlightAlpha + Shades.RowHighlightAlpha);
            ShapePainter.Box(pass, look.Shapes, outer, (int)outer.Height >> 1, 0, color, metrics.FocusLine);
        }

        if (!chosen)
        {
            return;
        }

        var tick = ColorMath.Readable(0xFFFFFFFF, argb, TickContrast);
        ButtonPainter.GlyphIn(pass, look, swatch, GlyphKind.Check, tick);
    }
}
