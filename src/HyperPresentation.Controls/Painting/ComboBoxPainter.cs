// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a combo box: a button with the chosen item from its start and an arrow at its end.</summary>
public static class ComboBoxPainter
{
    /// <summary>Measures a combo box wide enough for its longest item.</summary>
    /// <param name="look">The look.</param>
    /// <param name="widest">The width of the longest item's text.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, double widest)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var width = metrics.Padding + widest + metrics.Spacing + metrics.IconSize + metrics.Padding;
        return new(Math.Max(metrics.ButtonMinWidth, Math.Ceiling(width)), metrics.ControlHeight);
    }

    /// <summary>Draws a combo box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The combo box.</param>
    /// <param name="text">The chosen item.</param>
    /// <param name="state">The state; <see cref="ControlState.Checked"/> shows its list is open.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state)
    {
        var colors = Shades.Button(look, state);
        var metrics = look.Metrics;
        ShapePainter.Box(pass, look.Shapes, bounds, metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        var arrow = new LayoutRect(bounds.Right - metrics.Padding - metrics.IconSize, bounds.Y, metrics.IconSize, bounds.Height);
        var glyph = Shades.Has(state, ControlState.Checked) ? GlyphKind.ChevronUp : GlyphKind.ChevronDown;
        ButtonPainter.GlyphIn(pass, look, arrow, glyph, colors.Text);
        var left = bounds.X + metrics.Padding;
        Labels.Leading(pass, look, new(left, bounds.Y, Math.Max(0, arrow.X - metrics.Spacing - left), bounds.Height), text, colors.Text, look.Body);
    }
}
