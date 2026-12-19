// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a button that opens a menu: its label with a down chevron at its end, and for a split button a line before the chevron.</summary>
public static class MenuButtonPainter
{
    /// <summary>Measures a menu button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <param name="glyph">Whether it has a glyph.</param>
    /// <returns>The size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static ControlSize Measure(ControlLook look, string text, bool glyph) => Measure(look, text, glyph, false);

    /// <summary>Measures a menu button, which on a bar is no wider than its icon, label and chevron.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <param name="glyph">Whether it has a glyph.</param>
    /// <param name="flat">Whether it stands on a bar.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text, bool glyph, bool flat)
    {
        ArgumentNullException.ThrowIfNull(look);
        var size = flat ? ToolButtonPainter.Measure(look, text, glyph) : ButtonPainter.Measure(look, text, glyph);
        return size with { Width = size.Width + ArrowWidth(look) };
    }

    /// <summary>Gets the chevron's part at the button's end, which a split button opens its menu from.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <returns>The part.</returns>
    public static LayoutRect ArrowBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var width = ArrowWidth(look);
        return new(bounds.Right - width, bounds.Y, width, bounds.Height);
    }

    /// <summary>Draws a menu button.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph, or <see cref="GlyphKind.None"/>.</param>
    /// <param name="text">The label.</param>
    /// <param name="split">Whether it is a split button.</param>
    /// <param name="state">The state; checked while its menu is open.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, string text, bool split, ControlState state) =>
        Draw(pass, look, bounds, new ButtonFace(glyph, null), text, split, state);

    /// <summary>Draws a menu button with an icon or a glyph.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="face">The icon or glyph.</param>
    /// <param name="text">The label.</param>
    /// <param name="split">Whether it is a split button.</param>
    /// <param name="state">The state; checked while its menu is open.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, ButtonFace face, string text, bool split, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        var arrow = ArrowBounds(look, bounds);
        var colors = Shades.Button(look, state);
        var metrics = look.Metrics;
        Frames.Draw(pass, look, bounds, colors);
        var main = bounds with { Width = Math.Max(0, arrow.X - bounds.X) };
        var left = main.X + metrics.Padding;
        if (!face.IsEmpty)
        {
            ButtonPainter.GlyphIn(pass, look, new(left, main.Y, metrics.IconSize, main.Height), face, colors.Text, state);
            left += metrics.IconSize + metrics.Spacing;
        }

        Labels.Leading(pass, look, new(left, main.Y, Math.Max(0, main.Right - left), main.Height), text, colors.Text, look.Body);
        ButtonPainter.GlyphIn(pass, look, arrow, GlyphKind.ChevronDown, colors.Text);
        if (!split)
        {
            return;
        }

        var inset = metrics.Spacing >> 1;
        pass.FillRect(new(arrow.X, bounds.Y + inset, metrics.Line, Math.Max(0, bounds.Height - inset - inset)), colors.Outline);
    }

    /// <summary>Gets the chevron part's width.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The width.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static double ArrowWidth(ControlLook look) => look.Metrics.IconSize + look.Metrics.Padding;
}
