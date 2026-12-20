// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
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
        var perRow = Math.Max(1, columns);
        var across = Math.Max(1, Math.Min(count, perRow));

        // Rounded up without adding first, which would overflow for counts near the largest number.
        var swatches = Math.Max(0, count);
        var rows = (swatches / perRow) + (swatches % perRow == 0 ? 0 : 1);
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

        // Fewer than one swatch a row lays out as one, as the measure does.
        var perRow = Math.Max(1, columns);
        var row = index / perRow;
        return new(bounds.X + ((index - (row * perRow)) * (double)cell), bounds.Y + (row * (double)cell), cell, cell);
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

        // Fewer than one swatch a row lays out as one, as the measure does. A row past the count holds no swatch, and checking
        // that first keeps the index below the largest number however tall the set is.
        var perRow = Math.Max(1, columns);
        var column = (int)((x - bounds.X) / cell);
        var row = Math.Floor((y - bounds.Y) / cell);
        if (column >= perRow || row >= count)
        {
            return -1;
        }

        var index = ((long)row * perRow) + column;
        return index < count ? (int)index : -1;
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
        var swatch = Inner(look, cell);
        ShapePainter.Box(pass, look.Shapes, swatch, (int)swatch.Height >> 1, argb, Shades.Separator(look.Palette.Window), look.Metrics.Line);
        var chosen = Shades.Has(state, ControlState.Checked);
        Ring(pass, look, cell, state);
        if (!chosen)
        {
            return;
        }

        var tick = ColorMath.Readable(0xFFFFFFFF, argb, TickContrast);
        ButtonPainter.GlyphIn(pass, look, swatch, GlyphKind.Check, tick);
    }

    /// <summary>Draws the swatch that opens a colour editor: an empty circle with a plus, ringed like the others while hovered or focused.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The swatch's cell.</param>
    /// <param name="state">The swatch's state: hovered under the pointer, focused when the keyboard is on it.</param>
    public static void DrawCustom(IFramePass pass, ControlLook look, in LayoutRect cell, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var swatch = Inner(look, cell);
        ShapePainter.Box(pass, look.Shapes, swatch, (int)swatch.Height >> 1, 0, Shades.Separator(look.Palette.Window), look.Metrics.Line);
        Ring(pass, look, cell, state);
        ButtonPainter.GlyphIn(pass, look, swatch, GlyphKind.Plus, look.Palette.Window.Foreground);
    }

    /// <summary>Gets the coloured disc of a swatch, inside its ring.</summary>
    /// <param name="look">The look.</param>
    /// <param name="cell">The swatch's cell.</param>
    /// <returns>The disc's box.</returns>
    private static LayoutRect Inner(ControlLook look, in LayoutRect cell)
    {
        var metrics = look.Metrics;
        var ring = metrics.FocusLine + metrics.Line;
        return cell.Inflate(-ring - metrics.Line, -ring - metrics.Line);
    }

    /// <summary>Draws the ring around a swatch that is chosen, hovered or focused.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="cell">The swatch's cell.</param>
    /// <param name="state">The swatch's state.</param>
    private static void Ring(IFramePass pass, ControlLook look, in LayoutRect cell, ControlState state)
    {
        var chosen = Shades.Has(state, ControlState.Checked);
        if (!chosen && !Shades.Has(state, ControlState.Hovered) && !Shades.Has(state, ControlState.Focused))
        {
            return;
        }

        var metrics = look.Metrics;
        var palette = look.Palette;
        var outer = cell.Inflate(-metrics.Line, -metrics.Line);
        var color = chosen || Shades.Has(state, ControlState.Focused) ? palette.Window.FocusDecoration : ColorMath.WithAlpha(palette.Accent, Shades.RowHighlightAlpha + Shades.RowHighlightAlpha);
        ShapePainter.Box(pass, look.Shapes, outer, (int)outer.Height >> 1, 0, color, metrics.FocusLine);
    }
}
