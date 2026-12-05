// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Shapes;
using HyperUI.Core.Layout;
using HyperUI.Windowing.Rendering;

namespace HyperUI.Controls.Painting;

/// <summary>Draws a level slider as Breeze does: a rounded groove filled with the accent up to a round handle.</summary>
public static class SliderPainter
{
    /// <summary>Measures a slider.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size: a few handles wide and a handle tall.</returns>
    public static ControlSize Measure(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new(look.Metrics.ButtonMinWidth + look.Metrics.ButtonMinWidth, Math.Max(look.Metrics.HandleSize, look.Metrics.RowHeight));
    }

    /// <summary>Gets the handle's box for a level.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="fraction">The level, from 0 to 1.</param>
    /// <returns>The handle's box.</returns>
    public static LayoutRect HandleBounds(ControlLook look, in LayoutRect bounds, double fraction)
    {
        ArgumentNullException.ThrowIfNull(look);
        var size = look.Metrics.HandleSize;
        var x = bounds.X + ((bounds.Width - size) * Math.Clamp(fraction, 0, 1));
        return new(Math.Round(x), Math.Round(bounds.Y + ((bounds.Height - size) * Ink.Half)), size, size);
    }

    /// <summary>Gets the level at a point across the slider, as when it is pressed or dragged.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The level, from 0 to 1.</returns>
    public static double FractionAt(ControlLook look, in LayoutRect bounds, double x)
    {
        ArgumentNullException.ThrowIfNull(look);
        var size = look.Metrics.HandleSize;
        var travel = bounds.Width - size;
        return travel <= 0 ? 0 : Math.Clamp((x - bounds.X - (size * Ink.Half)) / travel, 0, 1);
    }

    /// <summary>Draws a slider.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="fraction">The level, from 0 to 1.</param>
    /// <param name="state">The state of the handle.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, double fraction, ControlState state)
    {
        var handle = HandleBounds(look, bounds, fraction);
        var thickness = look.Metrics.GrooveThickness;
        var groove = new LayoutRect(bounds.X, Math.Round(bounds.Y + ((bounds.Height - thickness) * Ink.Half)), bounds.Width, thickness);
        var disabled = Shades.Has(state, ControlState.Disabled);
        var window = look.Palette.Window;
        var accent = disabled ? Shades.Fade(look.Palette.Accent, window.Background) : look.Palette.Accent;
        ShapePainter.Fill(pass, look.Shapes, groove, thickness >> 1, Shades.Groove(window));
        ShapePainter.Fill(pass, look.Shapes, groove with { Width = handle.X + (handle.Width * Ink.Half) - groove.X }, thickness >> 1, accent);
        var colors = Shades.Button(look, state & ~ControlState.Checked);
        ShapePainter.Box(pass, look.Shapes, handle, look.Metrics.HandleSize >> 1, colors.Fill, colors.Outline, colors.Line);
    }
}
