// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a level slider as Breeze does: a rounded groove filled with the accent up to a round handle.</summary>
public static class SliderPainter
{
    /// <summary>The most ticks drawn; a slider with more steps shows none, as they would crowd into a band.</summary>
    public static readonly int MostTicks = 24;

    /// <summary>Measures a slider.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size: a few handles wide and a handle tall.</returns>
    public static ControlSize Measure(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new(look.Metrics.ButtonMinWidth + look.Metrics.ButtonMinWidth, Math.Max(look.Metrics.HandleSize, look.Metrics.RowHeight));
    }

    /// <summary>Measures a slider across or up.</summary>
    /// <param name="look">The look.</param>
    /// <param name="vertical">Whether it runs up.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, bool vertical)
    {
        var size = Measure(look);
        return vertical ? new(size.Height, size.Width) : size;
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

    /// <summary>Gets the handle's box on a slider across or up; up puts the least at the bottom.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="fraction">The value as a share of the range.</param>
    /// <param name="vertical">Whether it runs up.</param>
    /// <returns>The handle.</returns>
    public static LayoutRect HandleBounds(ControlLook look, in LayoutRect bounds, double fraction, bool vertical)
    {
        if (!vertical)
        {
            return HandleBounds(look, bounds, fraction);
        }

        ArgumentNullException.ThrowIfNull(look);
        var size = look.Metrics.HandleSize;
        var y = bounds.Bottom - size - ((bounds.Height - size) * Math.Clamp(fraction, 0, 1));
        return new(Math.Round(bounds.X + ((bounds.Width - size) * Ink.Half)), Math.Round(y), size, size);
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

    /// <summary>Gets the share of the range at a point on a slider across or up.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <param name="vertical">Whether it runs up.</param>
    /// <returns>The share, from 0 to 1.</returns>
    public static double FractionAt(ControlLook look, in LayoutRect bounds, double x, double y, bool vertical)
    {
        if (!vertical)
        {
            return FractionAt(look, bounds, x);
        }

        ArgumentNullException.ThrowIfNull(look);
        var size = look.Metrics.HandleSize;
        var travel = bounds.Height - size;
        return travel <= 0 ? 0 : Math.Clamp((bounds.Bottom - y - (size * Ink.Half)) / travel, 0, 1);
    }

    /// <summary>Draws a slider across or up, with a tick for each step when there are few enough to read.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="fraction">The value as a share of the range.</param>
    /// <param name="state">The state.</param>
    /// <param name="vertical">Whether it runs up.</param>
    /// <param name="steps">The steps along the range, or 0 for no ticks.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, double fraction, ControlState state, bool vertical, int steps)
    {
        DrawTicks(pass, look, bounds, vertical, steps);
        if (!vertical)
        {
            Draw(pass, look, bounds, fraction, state);
            return;
        }

        var handle = HandleBounds(look, bounds, fraction, true);
        var thickness = look.Metrics.GrooveThickness;
        var groove = new LayoutRect(Math.Round(bounds.X + ((bounds.Width - thickness) * Ink.Half)), bounds.Y, thickness, bounds.Height);
        var window = look.Palette.Window;
        var accent = Shades.Has(state, ControlState.Disabled) ? Shades.Fade(look.Palette.Accent, window.Background) : look.Palette.Accent;
        ShapePainter.Fill(pass, look.Shapes, groove, thickness >> 1, Shades.Groove(window));
        var filled = handle.Y + (handle.Height * Ink.Half);
        ShapePainter.Fill(pass, look.Shapes, groove with { Y = filled, Height = Math.Max(0, groove.Bottom - filled) }, thickness >> 1, accent);
        var colors = Shades.Button(look, state & ~ControlState.Checked);
        ShapePainter.Box(pass, look.Shapes, handle, look.Metrics.HandleSize >> 1, colors.Fill, colors.Outline, colors.Line);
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

    /// <summary>
    /// Draws a short tick at each step, beside the groove where the handle's centre stops. A slider with no steps, or more than
    /// <see cref="MostTicks"/>, shows none, as that many would crowd into a band.
    /// </summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="vertical">Whether it runs up.</param>
    /// <param name="steps">The steps along the range.</param>
    public static void DrawTicks(IFramePass pass, ControlLook look, in LayoutRect bounds, bool vertical, int steps)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        if (steps <= 0 || steps > MostTicks)
        {
            return;
        }

        var line = look.Metrics.Line;
        var length = look.Metrics.Spacing >> 1;
        var color = Shades.Separator(look.Palette.Window);
        for (var i = 0; i <= steps; i++)
        {
            var centre = HandleBounds(look, bounds, i / (double)steps, vertical);
            var tick = vertical
                ? new LayoutRect(bounds.Right - length, Math.Round(centre.Y + (centre.Height * Ink.Half)), length, line)
                : new LayoutRect(Math.Round(centre.X + (centre.Width * Ink.Half)), bounds.Bottom - length, line, length);
            pass.FillRect(tick, color);
        }
    }
}
